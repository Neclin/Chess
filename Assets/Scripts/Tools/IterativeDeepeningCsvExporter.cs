#if UNITY_EDITOR
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using Chess.Core.Board;
using Chess.Core.Search;

namespace Chess.Tools
{
    public static class IterativeDeepeningCsvExporter
    {
        private const string OutputCsvPath = "docs/data/iterative-deepening.csv";

        private struct BenchmarkPosition
        {
            public string PositionName;
            public string Fen;
        }

        private struct IterativeDeepeningRunResult
        {
            public int TimeBudgetMs;
            public int DepthReached;
            public long Nodes;
            public long ElapsedMs;
            public string BestMove;
        }

        private struct FixedDepthRunResult
        {
            public long Nodes;
            public long ElapsedMs;
            public string BestMove;
        }

        private static readonly BenchmarkPosition[] BenchmarkPositions =
        {
            new BenchmarkPosition
            {
                PositionName = "start",
                Fen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1"
            },
            new BenchmarkPosition
            {
                PositionName = "kiwipete",
                Fen = "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1"
            },
            new BenchmarkPosition
            {
                PositionName = "endgame",
                Fen = "8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1"
            },
            new BenchmarkPosition
            {
                PositionName = "tactical",
                Fen = "rnbq1k1r/pp1Pbppp/2p5/8/2B5/8/PPP1NnPP/RNBQK2R w KQ - 1 8"
            }
        };

        private static readonly int[] TimeBudgetsMs = { 100, 500, 1000, 2000, 5000, 10000 };

        [MenuItem("Tools/Chess/Export Iterative Deepening CSV")]
        public static void ExportIterativeDeepeningCsv()
        {
            var totalStopwatch = Stopwatch.StartNew();
            var csvBuilder = new StringBuilder();
            csvBuilder.AppendLine("position,timeBudgetMs,depthReached,idNodes,idTimeMs,idBestMove,fixedNodes,fixedTimeMs,fixedBestMove");

            bool openingBookWasEnabled = OpeningBook.Enabled;
            OpeningBook.Enabled = false;
            SearchFeatureFlags featureFlagsBeforeExport = MinimaxSearch.Features;
            MinimaxSearch.ConfigFlags(useTranspositionTable: true, useMoveOrdering: true, useMagicBitboards: true, useQuiescence: true, useTaperedEval: true);
            try
            {
                var warmupBoard = FenParser.Parse(BenchmarkPositions[0].Fen);
                IterativeDeepening.Search(warmupBoard, maxDepth: 64, timeMs: 200);
                UnityEngine.Debug.Log("[ID] JIT warmup complete");

                foreach (var benchmarkPosition in BenchmarkPositions)
                {
                    UnityEngine.Debug.Log($"[ID] === position={benchmarkPosition.PositionName} ({benchmarkPosition.Fen}) ===");

                    var iterativeDeepeningRuns = new List<IterativeDeepeningRunResult>();
                    foreach (int timeBudgetMs in TimeBudgetsMs)
                    {
                        var board = FenParser.Parse(benchmarkPosition.Fen);
                        MinimaxSearch.ResetTTStats();
                        var iterationStopwatch = Stopwatch.StartNew();
                        IterativeDeepeningResult deepeningResult = IterativeDeepening.Search(board, maxDepth: 64, timeMs: timeBudgetMs);
                        iterationStopwatch.Stop();

                        iterativeDeepeningRuns.Add(new IterativeDeepeningRunResult
                        {
                            TimeBudgetMs = timeBudgetMs,
                            DepthReached = deepeningResult.DepthReached,
                            Nodes = deepeningResult.TotalNodes,
                            ElapsedMs = iterationStopwatch.ElapsedMilliseconds,
                            BestMove = deepeningResult.BestMove.ToString()
                        });

                        UnityEngine.Debug.Log($"[ID] {benchmarkPosition.PositionName} budget={timeBudgetMs}ms depth={deepeningResult.DepthReached} nodes={deepeningResult.TotalNodes} elapsed={iterationStopwatch.ElapsedMilliseconds}ms move={deepeningResult.BestMove}");
                    }

                    var fixedDepthResultsByDepth = new Dictionary<int, FixedDepthRunResult>();
                    foreach (var iterativeDeepeningRun in iterativeDeepeningRuns)
                    {
                        int depthToSearch = iterativeDeepeningRun.DepthReached;
                        if (fixedDepthResultsByDepth.ContainsKey(depthToSearch))
                            continue;

                        var board = FenParser.Parse(benchmarkPosition.Fen);
                        MinimaxSearch.ResetTTStats();
                        var iterationStopwatch = Stopwatch.StartNew();
                        SearchResult searchResult = MinimaxSearch.FindBestMove(board, depthToSearch);
                        iterationStopwatch.Stop();

                        fixedDepthResultsByDepth[depthToSearch] = new FixedDepthRunResult
                        {
                            Nodes = searchResult.NodesVisited,
                            ElapsedMs = iterationStopwatch.ElapsedMilliseconds,
                            BestMove = searchResult.BestMove.ToString()
                        };

                        UnityEngine.Debug.Log($"[Fixed] {benchmarkPosition.PositionName} depth={depthToSearch} nodes={searchResult.NodesVisited} elapsed={iterationStopwatch.ElapsedMilliseconds}ms move={searchResult.BestMove}");
                    }

                    foreach (var iterativeDeepeningRun in iterativeDeepeningRuns)
                    {
                        FixedDepthRunResult fixedDepthResult = fixedDepthResultsByDepth[iterativeDeepeningRun.DepthReached];
                        csvBuilder.Append(benchmarkPosition.PositionName).Append(',')
                                  .Append(iterativeDeepeningRun.TimeBudgetMs).Append(',')
                                  .Append(iterativeDeepeningRun.DepthReached).Append(',')
                                  .Append(iterativeDeepeningRun.Nodes).Append(',')
                                  .Append(iterativeDeepeningRun.ElapsedMs).Append(',')
                                  .Append(iterativeDeepeningRun.BestMove).Append(',')
                                  .Append(fixedDepthResult.Nodes).Append(',')
                                  .Append(fixedDepthResult.ElapsedMs).Append(',')
                                  .Append(fixedDepthResult.BestMove)
                                  .AppendLine();
                    }
                }

                string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
                string fullOutputPath = Path.Combine(projectRoot, OutputCsvPath);
                Directory.CreateDirectory(Path.GetDirectoryName(fullOutputPath));
                File.WriteAllText(fullOutputPath, csvBuilder.ToString());

                totalStopwatch.Stop();
                UnityEngine.Debug.Log($"[ID] Wrote {fullOutputPath} in {totalStopwatch.Elapsed.TotalSeconds:F1}s");
            }
            finally
            {
                OpeningBook.Enabled = openingBookWasEnabled;
                MinimaxSearch.ConfigFlags(
                    useTranspositionTable: (featureFlagsBeforeExport & SearchFeatureFlags.UseTranspositionTable) != 0,
                    useMoveOrdering: (featureFlagsBeforeExport & SearchFeatureFlags.UseMoveOrdering) != 0,
                    useMagicBitboards: (featureFlagsBeforeExport & SearchFeatureFlags.UseMagicBitboards) != 0,
                    useQuiescence: (featureFlagsBeforeExport & SearchFeatureFlags.UseQuiescence) != 0,
                    useTaperedEval: (featureFlagsBeforeExport & SearchFeatureFlags.UseTaperedEval) != 0);
            }
        }
    }
}
#endif
