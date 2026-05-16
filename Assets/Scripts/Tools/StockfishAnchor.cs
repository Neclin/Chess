using System;
using System.Collections.Generic;
using System.Text;
using Chess.Core.Board;
using Chess.Core.Moves;
using Chess.Core.Rules;
using Chess.Core.Search;

namespace Chess.Tools
{
    public sealed class AnchorLevelResult
    {
        public int UciElo;
        public int Games;
        public int TaperedWins;
        public int TaperedLosses;
        public int Draws;

        public double TaperedScoreFraction => Games == 0 ? 0.0 : (TaperedWins + 0.5 * Draws) / Games;
        public double TaperedScorePercent => TaperedScoreFraction * 100.0;
    }

    public readonly struct AnchorCrossover
    {
        public readonly double EstimatedElo;
        public readonly bool BelowFloor;
        public readonly bool AboveCeiling;

        public AnchorCrossover(double estimatedElo, bool belowFloor, bool aboveCeiling)
        {
            EstimatedElo = estimatedElo;
            BelowFloor = belowFloor;
            AboveCeiling = aboveCeiling;
        }
    }

    public enum AnchorOutcome { TaperedWin, TaperedLoss, Draw }

    public sealed class AnchorGameResult
    {
        public string OpeningFen;
        public bool TaperedPlayedWhite;
        public Chess.Core.Rules.GameResult Outcome;
        public System.Collections.Generic.List<Chess.Core.Moves.Move> Moves;
        public int Plies;

        public AnchorOutcome FromTaperedPerspective
        {
            get
            {
                if (Outcome == Chess.Core.Rules.GameResult.WhiteWinsByCheckmate)
                    return TaperedPlayedWhite ? AnchorOutcome.TaperedWin : AnchorOutcome.TaperedLoss;
                if (Outcome == Chess.Core.Rules.GameResult.BlackWinsByCheckmate)
                    return TaperedPlayedWhite ? AnchorOutcome.TaperedLoss : AnchorOutcome.TaperedWin;
                return AnchorOutcome.Draw;
            }
        }
    }

    public static partial class StockfishAnchor
    {
        public static double EloDifference(int wins, int losses, int draws)
        {
            double score = wins + 0.5 * draws;
            double counterScore = losses + 0.5 * draws;
            if (score <= 0.0) return -800.0;
            if (counterScore <= 0.0) return 800.0;
            return 400.0 * Math.Log10(score / counterScore);
        }

        public static double EloMargin(int games) => games <= 0 ? 0.0 : 400.0 / Math.Sqrt(games);

        public static AnchorCrossover InterpolateCrossover(IReadOnlyList<AnchorLevelResult> levelResults)
        {
            if (levelResults == null || levelResults.Count == 0)
                throw new ArgumentException("levelResults must be non-empty");

            var sortedLevels = new List<AnchorLevelResult>(levelResults);
            sortedLevels.Sort((first, second) => first.UciElo.CompareTo(second.UciElo));

            if (sortedLevels[0].TaperedScoreFraction < 0.5)
                return new AnchorCrossover(sortedLevels[0].UciElo, belowFloor: true, aboveCeiling: false);

            int lastIndex = sortedLevels.Count - 1;
            if (sortedLevels[lastIndex].TaperedScoreFraction > 0.5)
                return new AnchorCrossover(sortedLevels[lastIndex].UciElo, belowFloor: false, aboveCeiling: true);

            for (int levelIndex = 0; levelIndex < sortedLevels.Count - 1; levelIndex++)
            {
                double scoreLow = sortedLevels[levelIndex].TaperedScoreFraction;
                double scoreHigh = sortedLevels[levelIndex + 1].TaperedScoreFraction;
                if (scoreLow >= 0.5 && scoreHigh <= 0.5)
                {
                    int eloLow = sortedLevels[levelIndex].UciElo;
                    int eloHigh = sortedLevels[levelIndex + 1].UciElo;
                    double fraction = scoreLow == scoreHigh ? 0.0 : (scoreLow - 0.5) / (scoreLow - scoreHigh);
                    double estimatedElo = eloLow + fraction * (eloHigh - eloLow);
                    return new AnchorCrossover(estimatedElo, belowFloor: false, aboveCeiling: false);
                }
            }

            return new AnchorCrossover(sortedLevels[0].UciElo, belowFloor: false, aboveCeiling: false);
        }

        private const int MaximumPliesBeforeAdjudication = 400;

        public static AnchorGameResult PlayAnchorGame(EngineConfig taperedConfig, bool taperedPlaysWhite,
                                                      StockfishBridge stockfishBridge, string openingFen, int timeMs)
        {
            BoardState board = FenParser.Parse(openingFen);
            var repetitionHistory = new RepetitionHistory();
            repetitionHistory.Push(board.ZobristKey);
            var movesPlayed = new List<Move>();

            for (int plyIndex = 0; plyIndex < MaximumPliesBeforeAdjudication; plyIndex++)
            {
                GameResult positionResult = GameStateChecker.Evaluate(board);
                if (positionResult != GameResult.Ongoing)
                    return BuildAnchorGameResult(openingFen, taperedPlaysWhite, positionResult, movesPlayed, plyIndex);

                if (repetitionHistory.IsThreefold(board.ZobristKey))
                    return BuildAnchorGameResult(openingFen, taperedPlaysWhite,
                        GameResult.DrawByThreefoldRepetition, movesPlayed, plyIndex);

                bool taperedToMove = (board.SideToMove == PieceColor.White) == taperedPlaysWhite;

                Move chosenMove;
                if (taperedToMove)
                {
                    chosenMove = SelfPlayArena.ChooseMoveDetailed(board, taperedConfig).Move;
                }
                else
                {
                    string fen = FenParser.ToFen(board);
                    string uciMove = stockfishBridge.BestMove(fen, timeMs);
                    if (!UciMoveParser.TryParseUciMove(board, uciMove, out chosenMove))
                        throw new InvalidOperationException(
                            $"Stockfish returned a move that is not legal in the position. fen=\"{fen}\" move=\"{uciMove}\".");
                }

                MoveExecutor.MakeMove(board, chosenMove);
                movesPlayed.Add(chosenMove);
                repetitionHistory.Push(board.ZobristKey);
            }

            return BuildAnchorGameResult(openingFen, taperedPlaysWhite,
                GameResult.DrawByFiftyMoveRule, movesPlayed, MaximumPliesBeforeAdjudication);
        }

        private static AnchorGameResult BuildAnchorGameResult(string openingFen, bool taperedPlaysWhite,
                                                              GameResult outcome, List<Move> movesPlayed, int plies)
        {
            return new AnchorGameResult
            {
                OpeningFen = openingFen,
                TaperedPlayedWhite = taperedPlaysWhite,
                Outcome = outcome,
                Moves = movesPlayed,
                Plies = plies
            };
        }

        public static AnchorLevelResult RunLevel(EngineConfig taperedConfig, StockfishBridge stockfishBridge,
                                                  int uciElo, int games, int timeMs, int baseSeed,
                                                  Action<int, AnchorGameResult> onGameComplete)
        {
            stockfishBridge.SetStrength(uciElo);
            var levelResult = new AnchorLevelResult { UciElo = uciElo, Games = games };

            for (int gameIndex = 0; gameIndex < games; gameIndex++)
            {
                stockfishBridge.StartNewGame();
                MinimaxSearch.ResetTTStats();
                OpeningBook.SharedRandom = new Random(baseSeed + gameIndex + 1);
                bool taperedPlaysWhite = gameIndex % 2 == 0;

                AnchorGameResult gameResult = PlayAnchorGame(
                    taperedConfig, taperedPlaysWhite, stockfishBridge, SelfPlayArena.StartPositionFen, timeMs);

                switch (gameResult.FromTaperedPerspective)
                {
                    case AnchorOutcome.TaperedWin: levelResult.TaperedWins++; break;
                    case AnchorOutcome.TaperedLoss: levelResult.TaperedLosses++; break;
                    default: levelResult.Draws++; break;
                }
                onGameComplete?.Invoke(gameIndex, gameResult);
            }
            return levelResult;
        }

        public static SelfPlayArena.MatchResult ToMatchResult(AnchorGameResult gameResult,
                                                              string taperedName, string stockfishName)
        {
            return new SelfPlayArena.MatchResult
            {
                White = gameResult.TaperedPlayedWhite ? taperedName : stockfishName,
                Black = gameResult.TaperedPlayedWhite ? stockfishName : taperedName,
                OpeningFen = gameResult.OpeningFen,
                Outcome = gameResult.Outcome,
                Plies = gameResult.Plies,
                Moves = gameResult.Moves,
                ConfigurationAPlayedWhite = gameResult.TaperedPlayedWhite
            };
        }

        public static string BuildCsv(IReadOnlyList<AnchorLevelResult> levelResults, AnchorCrossover crossover,
                                       int timeMs, string stockfishLabel, DateTime captureDate)
        {
            string crossoverText = crossover.BelowFloor ? $"< {crossover.EstimatedElo:F0}"
                : crossover.AboveCeiling ? $"> {crossover.EstimatedElo:F0}"
                : $"~= {crossover.EstimatedElo:F0}";

            var csvBuilder = new StringBuilder();
            csvBuilder.AppendLine($"# crossover: tapered {crossoverText} Elo (50% vs strength-limited Stockfish); "
                + $"{timeMs} ms/move; {captureDate:yyyy-MM-dd}; {stockfishLabel}");
            csvBuilder.AppendLine("uciElo,games,taperedWins,taperedLosses,draws,taperedScorePct,eloDiff,eloMargin");

            foreach (AnchorLevelResult levelResult in levelResults)
            {
                double eloDiff = EloDifference(levelResult.TaperedWins, levelResult.TaperedLosses, levelResult.Draws);
                double eloMargin = EloMargin(levelResult.Games);
                csvBuilder.AppendLine(
                    $"{levelResult.UciElo},{levelResult.Games},{levelResult.TaperedWins},"
                    + $"{levelResult.TaperedLosses},{levelResult.Draws},"
                    + $"{levelResult.TaperedScorePercent:F1},{eloDiff:F1},{eloMargin:F1}");
            }
            return csvBuilder.ToString();
        }
    }
}
