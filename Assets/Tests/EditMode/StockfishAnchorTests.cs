using System.Collections.Generic;
using NUnit.Framework;
using Chess.Tools;

namespace Chess.Core.Tests
{
    public class StockfishAnchorTests
    {
        [Test]
        public void EloDifference_EqualScore_IsZero()
        {
            double eloDifference = StockfishAnchor.EloDifference(wins: 25, losses: 25, draws: 0);
            Assert.AreEqual(0.0, eloDifference, 0.001);
        }

        [Test]
        public void EloDifference_MoreWins_IsPositive()
        {
            double eloDifference = StockfishAnchor.EloDifference(wins: 30, losses: 20, draws: 0);
            Assert.AreEqual(70.43, eloDifference, 0.1);
        }

        [Test]
        public void EloDifference_AllWins_ClampsToPositiveBound()
        {
            double eloDifference = StockfishAnchor.EloDifference(wins: 50, losses: 0, draws: 0);
            Assert.AreEqual(800.0, eloDifference, 0.001);
        }

        [Test]
        public void EloDifference_AllLosses_ClampsToNegativeBound()
        {
            double eloDifference = StockfishAnchor.EloDifference(wins: 0, losses: 50, draws: 0);
            Assert.AreEqual(-800.0, eloDifference, 0.001);
        }

        [Test]
        public void EloMargin_FiftyGames_IsAboutFiftySeven()
        {
            Assert.AreEqual(56.57, StockfishAnchor.EloMargin(50), 0.1);
        }

        [Test]
        public void InterpolateCrossover_BracketedScore_InterpolatesLinearly()
        {
            var levelResults = new List<AnchorLevelResult>
            {
                new AnchorLevelResult { UciElo = 1320, Games = 50, TaperedWins = 35, TaperedLosses = 15, Draws = 0 },
                new AnchorLevelResult { UciElo = 1500, Games = 50, TaperedWins = 30, TaperedLosses = 20, Draws = 0 },
                new AnchorLevelResult { UciElo = 1700, Games = 50, TaperedWins = 20, TaperedLosses = 30, Draws = 0 },
                new AnchorLevelResult { UciElo = 1900, Games = 50, TaperedWins = 10, TaperedLosses = 40, Draws = 0 }
            };
            AnchorCrossover crossover = StockfishAnchor.InterpolateCrossover(levelResults);
            Assert.IsFalse(crossover.BelowFloor);
            Assert.IsFalse(crossover.AboveCeiling);
            Assert.AreEqual(1600.0, crossover.EstimatedElo, 0.001);
        }

        [Test]
        public void InterpolateCrossover_LosesEverywhere_ReportsBelowFloor()
        {
            var levelResults = new List<AnchorLevelResult>
            {
                new AnchorLevelResult { UciElo = 1320, Games = 50, TaperedWins = 15, TaperedLosses = 35, Draws = 0 },
                new AnchorLevelResult { UciElo = 1500, Games = 50, TaperedWins = 5, TaperedLosses = 45, Draws = 0 }
            };
            AnchorCrossover crossover = StockfishAnchor.InterpolateCrossover(levelResults);
            Assert.IsTrue(crossover.BelowFloor);
            Assert.AreEqual(1320.0, crossover.EstimatedElo, 0.001);
        }

        [Test]
        public void InterpolateCrossover_WinsEverywhere_ReportsAboveCeiling()
        {
            var levelResults = new List<AnchorLevelResult>
            {
                new AnchorLevelResult { UciElo = 1320, Games = 50, TaperedWins = 45, TaperedLosses = 5, Draws = 0 },
                new AnchorLevelResult { UciElo = 1500, Games = 50, TaperedWins = 40, TaperedLosses = 10, Draws = 0 }
            };
            AnchorCrossover crossover = StockfishAnchor.InterpolateCrossover(levelResults);
            Assert.IsTrue(crossover.AboveCeiling);
            Assert.AreEqual(1500.0, crossover.EstimatedElo, 0.001);
        }

        [Test]
        public void InterpolateCrossover_SingleLevelAtFiftyPercent_ReturnsThatLevel()
        {
            var levelResults = new List<AnchorLevelResult>
            {
                new AnchorLevelResult { UciElo = 1320, Games = 2, TaperedWins = 1, TaperedLosses = 1, Draws = 0 }
            };
            AnchorCrossover crossover = StockfishAnchor.InterpolateCrossover(levelResults);
            Assert.IsFalse(crossover.BelowFloor);
            Assert.IsFalse(crossover.AboveCeiling);
            Assert.AreEqual(1320.0, crossover.EstimatedElo, 0.001);
        }

        [Test]
        public void BuildCsv_EmitsCommentLineHeaderAndOneRowPerLevel()
        {
            var levelResults = new List<AnchorLevelResult>
            {
                new AnchorLevelResult { UciElo = 1320, Games = 50, TaperedWins = 30, TaperedLosses = 20, Draws = 0 },
                new AnchorLevelResult { UciElo = 1500, Games = 50, TaperedWins = 20, TaperedLosses = 30, Draws = 0 }
            };
            var crossover = new AnchorCrossover(1410.0, belowFloor: false, aboveCeiling: false);

            string csv = StockfishAnchor.BuildCsv(levelResults, crossover, timeMs: 100,
                stockfishLabel: "Stockfish test", captureDate: new System.DateTime(2026, 5, 16));

            string[] lines = csv.Split(new[] { "\r\n", "\n" }, System.StringSplitOptions.RemoveEmptyEntries);
            StringAssert.StartsWith("# crossover: tapered ~= 1410 Elo", lines[0]);
            Assert.AreEqual("uciElo,games,taperedWins,taperedLosses,draws,taperedScorePct,eloDiff,eloMargin", lines[1]);
            Assert.AreEqual(4, lines.Length);
            StringAssert.StartsWith("1320,50,30,20,0,", lines[2]);
        }
    }
}
