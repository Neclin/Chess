using System;
using System.Collections.Generic;
using System.IO;
using Chess.Core.Search;
using Chess.Tools;

namespace Chess.Anchor
{
    public static class Program
    {
        public static int Main(string[] commandLineArguments)
        {
            string stockfishPath = ParseStringFlag(commandLineArguments, "--stockfish", null);
            string bookPath = ParseStringFlag(commandLineArguments, "--book", null);
            int[] eloGrid = ParseEloGrid(ParseStringFlag(commandLineArguments, "--elo-grid", "1320,1500,1700,1900,2100"));
            int gamesPerLevel = ParseIntFlag(commandLineArguments, "--games", 50);
            int timeMs = ParseIntFlag(commandLineArguments, "--time-ms", 100);
            int baseSeed = ParseIntFlag(commandLineArguments, "--seed", 1);
            string outputDirectory = ParseStringFlag(commandLineArguments, "--out", Path.Combine("docs", "data"));

            if (string.IsNullOrEmpty(bookPath) || !File.Exists(bookPath))
            {
                Console.Error.WriteLine("error: --book <path> is required and must point to a Polyglot book file.");
                return 1;
            }
            if (eloGrid.Length == 0)
            {
                Console.Error.WriteLine("error: --elo-grid must list at least one UCI_Elo value.");
                return 1;
            }

            OpeningBook.Default = OpeningBook.LoadFromBytes(File.ReadAllBytes(bookPath));
            OpeningBook.Enabled = true;

            StockfishBridge stockfishBridge;
            try
            {
                stockfishBridge = string.IsNullOrEmpty(stockfishPath)
                    ? new StockfishBridge()
                    : new StockfishBridge(stockfishPath);
            }
            catch (Exception startupException)
                when (startupException is FileNotFoundException || startupException is InvalidOperationException)
            {
                Console.Error.WriteLine("error: could not start Stockfish. " + startupException.Message);
                return 1;
            }

            foreach (int uciElo in eloGrid)
            {
                if (uciElo < stockfishBridge.UciEloMin || uciElo > stockfishBridge.UciEloMax)
                    Console.Error.WriteLine($"warning: UCI_Elo {uciElo} is outside Stockfish's supported "
                        + $"range [{stockfishBridge.UciEloMin}, {stockfishBridge.UciEloMax}]; Stockfish will clamp it.");
            }

            EngineConfig taperedConfig = SelfPlayArena.CloneNamedConfig("tapered", searchDepth: 0, timeBudgetMs: timeMs);
            string timestamp = DateTime.Now.ToString("yyyyMMdd-HHmm");
            string pgnRootDirectory = Path.Combine(outputDirectory, $"stockfish-anchor-{timestamp}");

            var levelResults = new List<AnchorLevelResult>();
            using (stockfishBridge)
            {
                foreach (int uciElo in eloGrid)
                {
                    Console.WriteLine($"level UCI_Elo={uciElo}: playing {gamesPerLevel} games at {timeMs} ms/move...");
                    string levelPgnDirectory = Path.Combine(pgnRootDirectory, $"elo-{uciElo}");
                    Directory.CreateDirectory(levelPgnDirectory);
                    int runningWins = 0, runningLosses = 0, runningDraws = 0;

                    AnchorLevelResult levelResult = StockfishAnchor.RunLevel(
                        taperedConfig, stockfishBridge, uciElo, gamesPerLevel, timeMs, baseSeed,
                        (gameIndex, gameResult) =>
                        {
                            SelfPlayArena.MatchResult matchResult =
                                StockfishAnchor.ToMatchResult(gameResult, "tapered", $"stockfish-{uciElo}");
                            string pgn = SelfPlayArena.WriteMatchPgn(matchResult, $"stockfish-anchor-{uciElo}", gameIndex + 1);
                            string pgnFileName = $"game-{gameIndex + 1:D4}-{matchResult.White}-vs-{matchResult.Black}.pgn";
                            File.WriteAllText(Path.Combine(levelPgnDirectory, pgnFileName), pgn);

                            switch (gameResult.FromTaperedPerspective)
                            {
                                case AnchorOutcome.TaperedWin: runningWins++; break;
                                case AnchorOutcome.TaperedLoss: runningLosses++; break;
                                default: runningDraws++; break;
                            }
                            string taperedColour = gameResult.TaperedPlayedWhite ? "W" : "B";
                            string outcomeLabel = gameResult.FromTaperedPerspective switch
                            {
                                AnchorOutcome.TaperedWin => "win",
                                AnchorOutcome.TaperedLoss => "loss",
                                _ => "draw"
                            };
                            Console.WriteLine($"  [{gameIndex + 1}/{gamesPerLevel}] tapered({taperedColour}) {outcomeLabel} "
                                + $"({gameResult.Outcome}, {gameResult.Plies} plies) | {runningWins}W/{runningLosses}L/{runningDraws}D");
                        });

                    levelResults.Add(levelResult);
                    Console.WriteLine($"  -> tapered {levelResult.TaperedWins}W / {levelResult.TaperedLosses}L "
                        + $"/ {levelResult.Draws}D ({levelResult.TaperedScorePercent:F1}%)");
                }
            }

            AnchorCrossover crossover = StockfishAnchor.InterpolateCrossover(levelResults);
            string csv = StockfishAnchor.BuildCsv(levelResults, crossover, timeMs,
                "Stockfish (UCI_LimitStrength)", DateTime.Now);
            Directory.CreateDirectory(outputDirectory);
            string csvPath = Path.Combine(outputDirectory, "stockfish-anchor.csv");
            File.WriteAllText(csvPath, csv);

            string headline = crossover.BelowFloor ? $"below {crossover.EstimatedElo:F0}"
                : crossover.AboveCeiling ? $"above {crossover.EstimatedElo:F0}"
                : $"approximately {crossover.EstimatedElo:F0}";
            Console.WriteLine($"anchor: the tapered engine plays at {headline} Elo "
                + $"(vs strength-limited Stockfish, {timeMs} ms/move).");
            Console.WriteLine($"wrote {csvPath}");
            Console.WriteLine($"wrote PGNs under {pgnRootDirectory}");
            return 0;
        }

        private static int[] ParseEloGrid(string gridText)
        {
            var eloValues = new List<int>();
            foreach (string token in gridText.Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                if (int.TryParse(token.Trim(), out int eloValue))
                    eloValues.Add(eloValue);
            }
            return eloValues.ToArray();
        }

        private static int ParseIntFlag(string[] commandLineArguments, string flagName, int defaultValue)
        {
            for (int argumentIndex = 0; argumentIndex < commandLineArguments.Length - 1; argumentIndex++)
            {
                if (string.Equals(commandLineArguments[argumentIndex], flagName, StringComparison.OrdinalIgnoreCase)
                    && int.TryParse(commandLineArguments[argumentIndex + 1], out int parsedValue))
                    return parsedValue;
            }
            return defaultValue;
        }

        private static string ParseStringFlag(string[] commandLineArguments, string flagName, string defaultValue)
        {
            for (int argumentIndex = 0; argumentIndex < commandLineArguments.Length - 1; argumentIndex++)
            {
                if (string.Equals(commandLineArguments[argumentIndex], flagName, StringComparison.OrdinalIgnoreCase))
                    return commandLineArguments[argumentIndex + 1];
            }
            return defaultValue;
        }
    }
}
