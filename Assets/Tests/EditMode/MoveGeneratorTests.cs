using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Chess.Core.Board;
using Chess.Core.Moves;

namespace Chess.Core.Tests
{
    public class MoveGeneratorTests
    {
        [Test]
        public void GenerateLegalCaptures_StartingPosition_EmitsZeroCaptures()
        {
            var board = FenParser.Parse(FenParserTests.StartFen);
            var captureMoves = new List<Move>(64);
            MoveGenerator.GenerateLegalCaptures(board, captureMoves);
            Assert.AreEqual(0, captureMoves.Count);
        }

        [Test]
        public void GenerateLegalCaptures_KiwipetePosition_OnlyEmitsCaptureMoves()
        {
            var board = FenParser.Parse("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1");
            var captureMoves = new List<Move>(64);
            MoveGenerator.GenerateLegalCaptures(board, captureMoves);
            Assert.Greater(captureMoves.Count, 0);
            foreach (var captureMove in captureMoves)
                Assert.IsTrue(captureMove.IsCapture, $"non-capture move {captureMove} returned by GenerateLegalCaptures");
        }

        [Test]
        public void GenerateLegalCaptures_IsSubsetOfGenerateLegal()
        {
            var board = FenParser.Parse("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1");
            var allLegalMoves = new List<Move>(128);
            MoveGenerator.GenerateLegal(board, allLegalMoves);
            var captureMoves = new List<Move>(64);
            MoveGenerator.GenerateLegalCaptures(board, captureMoves);

            foreach (var captureMove in captureMoves)
                Assert.That(allLegalMoves.Any(legalMove => legalMove.ToString() == captureMove.ToString()),
                    $"capture {captureMove} not in legal-move set");
        }
    }
}
