using NUnit.Framework;
using Chess.Core.Board;
using Chess.Core.Moves;
using Chess.Tools;

namespace Chess.Core.Tests
{
    public class UciMoveParserTests
    {
        private const string StartPositionFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

        [Test]
        public void TryParseUciMove_PawnPush_FromStartPosition_Parses()
        {
            BoardState board = FenParser.Parse(StartPositionFen);
            bool parsed = UciMoveParser.TryParseUciMove(board, "e2e4", out Move move);
            Assert.IsTrue(parsed);
            Assert.AreEqual(Square.FromAlgebraic("e2"), move.FromSquare);
            Assert.AreEqual(Square.FromAlgebraic("e4"), move.ToSquare);
        }

        [Test]
        public void TryParseUciMove_KnightMove_FromStartPosition_Parses()
        {
            BoardState board = FenParser.Parse(StartPositionFen);
            bool parsed = UciMoveParser.TryParseUciMove(board, "g1f3", out Move move);
            Assert.IsTrue(parsed);
            Assert.AreEqual(Square.FromAlgebraic("g1"), move.FromSquare);
            Assert.AreEqual(Square.FromAlgebraic("f3"), move.ToSquare);
        }

        [Test]
        public void TryParseUciMove_Promotion_SelectsRequestedPiece()
        {
            BoardState board = FenParser.Parse("4k3/P7/8/8/8/8/8/4K3 w - - 0 1");
            bool parsed = UciMoveParser.TryParseUciMove(board, "a7a8q", out Move move);
            Assert.IsTrue(parsed);
            Assert.IsTrue(move.IsPromotion);
            Assert.AreEqual(PieceType.Queen, move.PromotionPiece);
        }

        [Test]
        public void TryParseUciMove_KingsideCastle_Parses()
        {
            BoardState board = FenParser.Parse("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");
            bool parsed = UciMoveParser.TryParseUciMove(board, "e1g1", out Move move);
            Assert.IsTrue(parsed);
            Assert.IsTrue(move.IsCastle);
        }

        [Test]
        public void TryParseUciMove_EnPassantCapture_Parses()
        {
            BoardState board = FenParser.Parse("4k3/8/8/3pP3/8/8/8/4K3 w - d6 0 1");
            bool parsed = UciMoveParser.TryParseUciMove(board, "e5d6", out Move move);
            Assert.IsTrue(parsed);
            Assert.AreEqual(Square.FromAlgebraic("d6"), move.ToSquare);
        }

        [Test]
        public void TryParseUciMove_IllegalMove_ReturnsFalse()
        {
            BoardState board = FenParser.Parse(StartPositionFen);
            bool parsed = UciMoveParser.TryParseUciMove(board, "e2e5", out Move move);
            Assert.IsFalse(parsed);
        }

        [Test]
        public void TryParseUciMove_TooShortString_ReturnsFalse()
        {
            BoardState board = FenParser.Parse(StartPositionFen);
            bool parsed = UciMoveParser.TryParseUciMove(board, "e2", out Move move);
            Assert.IsFalse(parsed);
        }
    }
}
