using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Chess.Core.Board;
using Chess.Core.Moves;
using Chess.Core.Rules;
using Chess.Core.Search;
using Chess.Tools;

namespace Chess.Core.Tests
{
    public class SelfPlayArenaTests
    {
        [TearDown]
        public void RestoreDefaultSearchFlags()
        {
            MinimaxSearch.ConfigFlags(useTranspositionTable: true, useMoveOrdering: true, useMagicBitboards: true, useQuiescence: true, useTaperedEval: true);
        }

        [Test, Timeout(60000)]
        public void TwoConfigsCanFinishOneGame()
        {
            var fasterEngineConfig = new EngineConfig { Name = "faster", Depth = 1 };
            var slowerEngineConfig = new EngineConfig { Name = "slower", Depth = 2 };

            var matchResults = SelfPlayArena.RunMatch(slowerEngineConfig, fasterEngineConfig, games: 1);

            Assert.AreEqual(1, matchResults.Count);
            Assert.AreNotEqual(GameResult.Ongoing, matchResults[0].Outcome);
            Assert.Greater(matchResults[0].Plies, 0);
            Assert.AreEqual(matchResults[0].Plies, matchResults[0].Moves.Count);
        }

        [Test]
        public void RunMatchAlternatesColours()
        {
            var firstEngineConfig = new EngineConfig { Name = "first", Depth = 1 };
            var secondEngineConfig = new EngineConfig { Name = "second", Depth = 1 };

            var matchResults = SelfPlayArena.RunMatch(firstEngineConfig, secondEngineConfig, games: 2);

            Assert.AreEqual(2, matchResults.Count);
            Assert.AreEqual("first", matchResults[0].White);
            Assert.AreEqual("second", matchResults[0].Black);
            Assert.IsTrue(matchResults[0].ConfigurationAPlayedWhite);
            Assert.AreEqual("second", matchResults[1].White);
            Assert.AreEqual("first", matchResults[1].Black);
            Assert.IsFalse(matchResults[1].ConfigurationAPlayedWhite);
        }

        [Test]
        public void SummariseCountsWinsLossesDraws()
        {
            var matchResults = new List<SelfPlayArena.MatchResult>
            {
                new SelfPlayArena.MatchResult { White = "A", Black = "B", Outcome = GameResult.WhiteWinsByCheckmate, ConfigurationAPlayedWhite = true },
                new SelfPlayArena.MatchResult { White = "B", Black = "A", Outcome = GameResult.BlackWinsByCheckmate, ConfigurationAPlayedWhite = false },
                new SelfPlayArena.MatchResult { White = "A", Black = "B", Outcome = GameResult.DrawByStalemate, ConfigurationAPlayedWhite = true }
            };

            string summary = SelfPlayArena.Summarise(matchResults, aName: "A");

            StringAssert.Contains("2W", summary);
            StringAssert.Contains("0L", summary);
            StringAssert.Contains("1D", summary);
            StringAssert.Contains("3 games", summary);
        }

        [Test]
        public void Summarise_DistinguishesIdenticalConfigNames_UsingSidePlayed()
        {
            var matchResults = new List<SelfPlayArena.MatchResult>
            {
                new SelfPlayArena.MatchResult { White = "baseline", Black = "baseline", Outcome = GameResult.WhiteWinsByCheckmate, ConfigurationAPlayedWhite = true },
                new SelfPlayArena.MatchResult { White = "baseline", Black = "baseline", Outcome = GameResult.BlackWinsByCheckmate, ConfigurationAPlayedWhite = true },
                new SelfPlayArena.MatchResult { White = "baseline", Black = "baseline", Outcome = GameResult.WhiteWinsByCheckmate, ConfigurationAPlayedWhite = false },
                new SelfPlayArena.MatchResult { White = "baseline", Black = "baseline", Outcome = GameResult.BlackWinsByCheckmate, ConfigurationAPlayedWhite = false }
            };

            string summary = SelfPlayArena.Summarise(matchResults, aName: "baseline");

            StringAssert.Contains("2W", summary);
            StringAssert.Contains("2L", summary);
            StringAssert.Contains("0D", summary);
        }

        [Test]
        public void ChooseMove_ReturnsLegalMoveForEachNamedConfig()
        {
            foreach (string configurationName in SelfPlayArena.NamedConfigs.Keys)
            {
                var board = FenParser.Parse(SelfPlayArena.StartPositionFen);
                var legalMoves = new List<Move>(64);
                MoveGenerator.GenerateLegal(board, legalMoves);

                EngineConfig configurationAtDepthOne = SelfPlayArena.CloneNamedConfig(configurationName, searchDepth: 1, timeBudgetMs: 0);
                Move chosenMove = SelfPlayArena.ChooseMove(board, configurationAtDepthOne);

                Assert.That(legalMoves.Any(legalMove => legalMove.ToString() == chosenMove.ToString()),
                    $"config '{configurationName}' returned move '{chosenMove}' which is not legal in the start position");
            }
        }

        [Test]
        public void CloneNamedConfig_AppliesDepthAndTimeOverrides()
        {
            EngineConfig taperedClone = SelfPlayArena.CloneNamedConfig("tapered", searchDepth: 7, timeBudgetMs: 500);
            Assert.AreEqual("tapered", taperedClone.Name);
            Assert.IsTrue(taperedClone.UseTranspositionTable);
            Assert.IsTrue(taperedClone.UseMoveOrdering);
            Assert.IsTrue(taperedClone.UseMagicBitboards);
            Assert.IsTrue(taperedClone.UseQuiescence);
            Assert.IsTrue(taperedClone.UseTaperedEval);
            Assert.AreEqual(7, taperedClone.Depth);
            Assert.AreEqual(500, taperedClone.TimeMs);
        }
    }
}
