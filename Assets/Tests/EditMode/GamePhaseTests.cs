using NUnit.Framework;
using Chess.Core.Board;
using Chess.Core.Search;

namespace Chess.Core.Tests
{
    public class GamePhaseTests
    {
        [Test]
        public void StartingPosition_ReturnsMaximumPhase()
        {
            var board = FenParser.Parse(FenParserTests.StartFen);
            Assert.AreEqual(GamePhase.MaximumPhase, GamePhase.Compute(board));
        }

        [Test]
        public void PawnOnlyEndgame_ReturnsZero()
        {
            var board = FenParser.Parse("4k3/pppppppp/8/8/8/8/PPPPPPPP/4K3 w - - 0 1");
            Assert.AreEqual(0, GamePhase.Compute(board));
        }

        [Test]
        public void KingAndKingEndgame_ReturnsZero()
        {
            var board = FenParser.Parse("4k3/8/8/8/8/8/8/4K3 w - - 0 1");
            Assert.AreEqual(0, GamePhase.Compute(board));
        }

        [Test]
        public void RemovingBothQueens_LowersPhaseFromStartingPosition()
        {
            int startingPhase = GamePhase.Compute(FenParser.Parse(FenParserTests.StartFen));
            int noQueensPhase = GamePhase.Compute(FenParser.Parse("rnb1kbnr/pppppppp/8/8/8/8/PPPPPPPP/RNB1KBNR w KQkq - 0 1"));
            Assert.Less(noQueensPhase, startingPhase);
        }

        [Test]
        public void Phase_IsMonotonicAsMajorPiecesAreRemoved()
        {
            int phaseStarting   = GamePhase.Compute(FenParser.Parse(FenParserTests.StartFen));
            int phaseNoQueens   = GamePhase.Compute(FenParser.Parse("rnb1kbnr/pppppppp/8/8/8/8/PPPPPPPP/RNB1KBNR w KQkq - 0 1"));
            int phaseNoQueensNoRooks = GamePhase.Compute(FenParser.Parse("1nb1kbn1/pppppppp/8/8/8/8/PPPPPPPP/1NB1KBN1 w - - 0 1"));
            int phaseMinorsOnly = GamePhase.Compute(FenParser.Parse("4kbn1/pppppppp/8/8/8/8/PPPPPPPP/1NB1K3 w - - 0 1"));

            Assert.Greater(phaseStarting, phaseNoQueens);
            Assert.Greater(phaseNoQueens, phaseNoQueensNoRooks);
            Assert.Greater(phaseNoQueensNoRooks, phaseMinorsOnly);
        }
    }
}
