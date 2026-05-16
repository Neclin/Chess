using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Chess.Core.Board;
using Chess.Core.Moves;
using Chess.Core.Notation;
using Chess.Core.Rules;
using Chess.Core.Search;

namespace Chess.Tools
{
    public sealed class EngineConfig
    {
        public string Name = "config";
        public bool UseTranspositionTable = true;
        public bool UseMoveOrdering = true;
        public bool UseMagicBitboards = true;
        public bool UseQuiescence = true;
        public bool UseTaperedEval = true;
        public int Depth = 4;
        public int TimeMs = 0;
    }

    public static class SelfPlayArena
    {
        public const string StartPositionFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
        private const int MaximumPliesBeforeAdjudication = 400;

        public static readonly Dictionary<string, EngineConfig> NamedConfigs = new Dictionary<string, EngineConfig>(StringComparer.OrdinalIgnoreCase)
        {
            ["baseline"] = new EngineConfig { Name = "baseline", UseTranspositionTable = false, UseMoveOrdering = false, UseMagicBitboards = false, UseQuiescence = false, UseTaperedEval = false },
            ["tt"]       = new EngineConfig { Name = "tt",       UseTranspositionTable = true,  UseMoveOrdering = false, UseMagicBitboards = false, UseQuiescence = false, UseTaperedEval = false },
            ["ordering"] = new EngineConfig { Name = "ordering", UseTranspositionTable = true,  UseMoveOrdering = true,  UseMagicBitboards = false, UseQuiescence = false, UseTaperedEval = false },
            ["magic"]    = new EngineConfig { Name = "magic",    UseTranspositionTable = true,  UseMoveOrdering = true,  UseMagicBitboards = true,  UseQuiescence = false, UseTaperedEval = false },
            ["qsearch"]  = new EngineConfig { Name = "qsearch",  UseTranspositionTable = true,  UseMoveOrdering = true,  UseMagicBitboards = true,  UseQuiescence = true,  UseTaperedEval = false },
            ["tapered"]  = new EngineConfig { Name = "tapered",  UseTranspositionTable = true,  UseMoveOrdering = true,  UseMagicBitboards = true,  UseQuiescence = true,  UseTaperedEval = true  }
        };

        public static EngineConfig CloneNamedConfig(string configurationName, int searchDepth, int timeBudgetMs)
        {
            if (!NamedConfigs.TryGetValue(configurationName, out var template))
                throw new ArgumentException($"Unknown config '{configurationName}'. Known: {string.Join(", ", NamedConfigs.Keys)}");
            return new EngineConfig
            {
                Name = template.Name,
                UseTranspositionTable = template.UseTranspositionTable,
                UseMoveOrdering = template.UseMoveOrdering,
                UseMagicBitboards = template.UseMagicBitboards,
                UseQuiescence = template.UseQuiescence,
                UseTaperedEval = template.UseTaperedEval,
                Depth = searchDepth,
                TimeMs = timeBudgetMs
            };
        }

        public sealed class MatchResult
        {
            public string White;
            public string Black;
            public string OpeningFen = StartPositionFen;
            public GameResult Outcome;
            public int Plies;
            public List<Move> Moves = new List<Move>();
            public bool ConfigurationAPlayedWhite;
        }

        public readonly struct ChooseMoveResult
        {
            public readonly Move Move;
            public readonly int DepthReached;
            public readonly int Score;
            public readonly long Nodes;
            public readonly long ElapsedMilliseconds;

            public ChooseMoveResult(Move move, int depthReached, int score, long nodes, long elapsedMilliseconds)
            {
                Move = move;
                DepthReached = depthReached;
                Score = score;
                Nodes = nodes;
                ElapsedMilliseconds = elapsedMilliseconds;
            }
        }

        public sealed class MoveTrace
        {
            public int Ply;
            public PieceColor SideToMove;
            public string SideName;
            public Move Move;
            public int DepthReached;
            public int Score;
            public long Nodes;
            public long ElapsedMilliseconds;
        }

        public static Move ChooseMove(BoardState board, EngineConfig sideConfig) =>
            ChooseMoveDetailed(board, sideConfig).Move;

        public static ChooseMoveResult ChooseMoveDetailed(BoardState board, EngineConfig sideConfig)
        {
            MinimaxSearch.ConfigFlags(
                sideConfig.UseTranspositionTable,
                sideConfig.UseMoveOrdering,
                sideConfig.UseMagicBitboards,
                sideConfig.UseQuiescence,
                sideConfig.UseTaperedEval);

            MinimaxSearch.ResetTTStats();

            var stopwatch = Stopwatch.StartNew();
            if (sideConfig.TimeMs > 0)
            {
                var iterativeResult = IterativeDeepening.Search(board, maxDepth: 64, timeMs: sideConfig.TimeMs);
                stopwatch.Stop();
                return new ChooseMoveResult(
                    iterativeResult.BestMove,
                    iterativeResult.DepthReached,
                    iterativeResult.Score,
                    iterativeResult.TotalNodes,
                    stopwatch.ElapsedMilliseconds);
            }

            var fixedDepthResult = MinimaxSearch.FindBestMove(board, sideConfig.Depth);
            stopwatch.Stop();
            return new ChooseMoveResult(
                fixedDepthResult.BestMove,
                sideConfig.Depth,
                fixedDepthResult.Score,
                fixedDepthResult.NodesVisited,
                stopwatch.ElapsedMilliseconds);
        }

        public static List<MatchResult> RunMatch(EngineConfig configurationA, EngineConfig configurationB, int games,
                                                 string[] openingFens = null, int randomSeed = 1)
        {
            var matchResults = new List<MatchResult>(games);
            var openingPicker = new Random(randomSeed);

            for (int gameIndex = 0; gameIndex < games; gameIndex++)
            {
                string openingFen = openingFens != null && openingFens.Length > 0
                    ? openingFens[openingPicker.Next(openingFens.Length)]
                    : StartPositionFen;

                bool configurationAPlaysWhite = gameIndex % 2 == 0;
                EngineConfig whiteConfig = configurationAPlaysWhite ? configurationA : configurationB;
                EngineConfig blackConfig = configurationAPlaysWhite ? configurationB : configurationA;

                var matchResult = PlayGame(whiteConfig, blackConfig, openingFen,
                                           configurationAPlaysWhite ? configurationA.Name : configurationB.Name,
                                           configurationAPlaysWhite ? configurationB.Name : configurationA.Name);
                matchResult.ConfigurationAPlayedWhite = configurationAPlaysWhite;
                matchResults.Add(matchResult);
            }
            return matchResults;
        }

        public static MatchResult PlayGame(EngineConfig whiteConfig, EngineConfig blackConfig,
                                            string startFen, string whiteName, string blackName) =>
            PlayGame(whiteConfig, blackConfig, startFen, whiteName, blackName, onMove: null);

        public static MatchResult PlayGame(EngineConfig whiteConfig, EngineConfig blackConfig,
                                            string startFen, string whiteName, string blackName,
                                            Action<MoveTrace> onMove)
        {
            var board = FenParser.Parse(startFen);
            var matchResult = new MatchResult
            {
                White = whiteName,
                Black = blackName,
                OpeningFen = startFen
            };

            MinimaxSearch.ResetTTStats();

            for (int plyIndex = 0; plyIndex < MaximumPliesBeforeAdjudication; plyIndex++)
            {
                GameResult positionResult = GameStateChecker.Evaluate(board);
                if (positionResult != GameResult.Ongoing)
                {
                    matchResult.Outcome = positionResult;
                    matchResult.Plies = plyIndex;
                    return matchResult;
                }

                PieceColor sideToMove = board.SideToMove;
                EngineConfig sideToMoveConfig = sideToMove == PieceColor.White ? whiteConfig : blackConfig;
                ChooseMoveResult moveResult = ChooseMoveDetailed(board, sideToMoveConfig);

                if (onMove != null)
                    onMove(new MoveTrace
                    {
                        Ply = plyIndex + 1,
                        SideToMove = sideToMove,
                        SideName = sideToMove == PieceColor.White ? whiteName : blackName,
                        Move = moveResult.Move,
                        DepthReached = moveResult.DepthReached,
                        Score = moveResult.Score,
                        Nodes = moveResult.Nodes,
                        ElapsedMilliseconds = moveResult.ElapsedMilliseconds
                    });

                MoveExecutor.MakeMove(board, moveResult.Move);
                matchResult.Moves.Add(moveResult.Move);
            }

            matchResult.Outcome = GameResult.DrawByFiftyMoveRule;
            matchResult.Plies = MaximumPliesBeforeAdjudication;
            return matchResult;
        }

        public static string Summarise(List<MatchResult> matchResults, string aName)
        {
            int aWins = 0, aLosses = 0, draws = 0;
            foreach (var result in matchResults)
            {
                switch (result.Outcome)
                {
                    case GameResult.WhiteWinsByCheckmate:
                        if (result.ConfigurationAPlayedWhite) aWins++; else aLosses++;
                        break;
                    case GameResult.BlackWinsByCheckmate:
                        if (result.ConfigurationAPlayedWhite) aLosses++; else aWins++;
                        break;
                    default:
                        draws++;
                        break;
                }
            }
            return $"{aName}: {aWins}W / {aLosses}L / {draws}D over {matchResults.Count} games";
        }

        public static string WriteMatchPgn(MatchResult matchResult, string eventName, int round)
        {
            var headers = new PgnHeaders
            {
                Event = eventName,
                Site = "self-play",
                Date = DateTime.Today.ToString("yyyy.MM.dd"),
                Round = round.ToString(),
                White = matchResult.White,
                Black = matchResult.Black
            };
            var startBoard = FenParser.Parse(matchResult.OpeningFen);
            return PgnWriter.Write(startBoard, matchResult.Moves, matchResult.Outcome, headers);
        }

        public static string DumpMatchPgnsToDirectory(List<MatchResult> matchResults, string directoryPath, string eventName)
        {
            Directory.CreateDirectory(directoryPath);
            for (int gameIndex = 0; gameIndex < matchResults.Count; gameIndex++)
            {
                string fileName = $"game-{gameIndex + 1:D4}-{matchResults[gameIndex].White}-vs-{matchResults[gameIndex].Black}.pgn";
                string filePath = Path.Combine(directoryPath, SanitiseFileName(fileName));
                File.WriteAllText(filePath, WriteMatchPgn(matchResults[gameIndex], eventName, gameIndex + 1));
            }
            return directoryPath;
        }

        private static string SanitiseFileName(string fileName)
        {
            foreach (char invalidCharacter in Path.GetInvalidFileNameChars())
                fileName = fileName.Replace(invalidCharacter, '_');
            return fileName;
        }
    }
}
