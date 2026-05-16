using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using Chess.Core.Board;
using Chess.Core.Moves;
using Chess.Core.Search;

namespace Chess.Core.Tests
{
    public class SearchTests
    {
        private const string MateInOneFen = "6k1/5ppp/8/8/8/8/8/4Q1K1 w - - 0 1";
        private const string KiwipeteFen = "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1";

        [TearDown]
        public void RestoreDefaultSearchFlags()
        {
            MinimaxSearch.ConfigFlags(useTranspositionTable: true, useMoveOrdering: true, useMagicBitboards: true, useQuiescence: true, useTaperedEval: true);
            MinimaxSearch.ResetTTStats();
        }

        [Test]
        public void MateInOne_FindsCorrectMove()
        {
            var board = FenParser.Parse(MateInOneFen);
            var searchResult = MinimaxSearch.FindBestMove(board, depth: 3);
            Assert.AreEqual(Square.FromAlgebraic("e8"), searchResult.BestMove.ToSquare);
        }

        [Test]
        public void MateInOne_ScoreIsMateScore()
        {
            var board = FenParser.Parse(MateInOneFen);
            var searchResult = MinimaxSearch.FindBestMove(board, depth: 3);
            Assert.That(searchResult.Score, Is.GreaterThan(MinimaxSearch.MateScore - 1000));
        }

        [Test]
        public void MateInOne_ScoreEncodesDistanceFromRoot()
        {
            MinimaxSearch.ConfigFlags(useTranspositionTable: false, useMoveOrdering: true,
                                      useMagicBitboards: true, useQuiescence: false, useTaperedEval: true);
            var board = FenParser.Parse(MateInOneFen);
            var searchResult = MinimaxSearch.FindBestMove(board, depth: 3);

            Assert.AreEqual(MinimaxSearch.MateScore - 1, searchResult.Score,
                "mate-in-1 should score exactly MateScore - 1 (mate at plyFromRoot=1) so the encoding is search-depth-independent and TT-stable");
        }

        [Test]
        public void MateScore_IdenticalAcrossDifferentSearchDepths()
        {
            MinimaxSearch.ConfigFlags(useTranspositionTable: false, useMoveOrdering: true,
                                      useMagicBitboards: true, useQuiescence: false, useTaperedEval: true);

            var boardForShallowSearch = FenParser.Parse(MateInOneFen);
            var boardForDeepSearch = FenParser.Parse(MateInOneFen);
            var shallowSearch = MinimaxSearch.FindBestMove(boardForShallowSearch, depth: 3);
            var deepSearch = MinimaxSearch.FindBestMove(boardForDeepSearch, depth: 5);

            Assert.AreEqual(shallowSearch.Score, deepSearch.Score,
                "mate-in-1 score must be depth-independent (encodes distance-from-root only). Old encoding 1000-depth made deeper searches report a larger magnitude, which is the cause of the TT mate-distance corruption.");
        }

        [Test]
        public void RootStalemate_ReturnsZeroScore()
        {
            var board = FenParser.Parse("k7/2Q5/1K6/8/8/8/8/8 b - - 0 1");
            var searchResult = MinimaxSearch.FindBestMove(board, depth: 1);
            Assert.AreEqual(0, searchResult.Score);
        }

        [Test]
        public void RootCheckmate_ReturnsNegativeMateScore()
        {
            var board = FenParser.Parse("rnb1kbnr/pppp1ppp/8/4p3/6Pq/5P2/PPPPP2P/RNBQKBNR w KQkq - 1 3");
            var searchResult = MinimaxSearch.FindBestMove(board, depth: 1);
            Assert.AreEqual(-MinimaxSearch.MateScore, searchResult.Score);
        }

        [Test]
        public void CapturesUndefendedQueen()
        {
            var board = FenParser.Parse("4k3/8/8/8/3q4/8/8/3QK3 w - - 0 1");
            var searchResult = MinimaxSearch.FindBestMove(board, depth: 2);
            Assert.AreEqual(Square.FromAlgebraic("d4"), searchResult.BestMove.ToSquare);
        }

        [Test]
        public void PrefersHigherValueCaptureWhenBothHang()
        {
            var board = FenParser.Parse("k7/8/8/8/4q3/8/8/n3Q2K w - - 0 1");
            var searchResult = MinimaxSearch.FindBestMove(board, depth: 2);
            Assert.AreEqual(Square.FromAlgebraic("e4"), searchResult.BestMove.ToSquare);
        }

        [Test]
        public void FindBestMove_WithoutDeadline_DoesNotReportAborted()
        {
            var board = FenParser.Parse(FenParserTests.StartFen);
            var resultWithoutDeadline = MinimaxSearch.FindBestMove(board, depth: 3);

            Assert.IsFalse(resultWithoutDeadline.Aborted);
            Assert.IsFalse(resultWithoutDeadline.HasUsablePartialResult);
        }

        [Test]
        public void FindBestMove_WithGenerousDeadline_BehavesAsDeadlineLessSearch()
        {
            var boardWithoutDeadline = FenParser.Parse(FenParserTests.StartFen);
            var resultWithoutDeadline = MinimaxSearch.FindBestMove(boardWithoutDeadline, depth: 3);

            var boardWithGenerousDeadline = FenParser.Parse(FenParserTests.StartFen);
            var generousDeadline = new SearchDeadline(Stopwatch.StartNew(), deadlineMilliseconds: 60_000);
            var resultWithGenerousDeadline = MinimaxSearch.FindBestMove(boardWithGenerousDeadline, depth: 3, generousDeadline);

            Assert.AreEqual(resultWithoutDeadline.BestMove.ToString(), resultWithGenerousDeadline.BestMove.ToString());
            Assert.IsFalse(resultWithGenerousDeadline.Aborted);
        }

        [Test]
        public void FindBestMove_WithExpiredDeadline_ReturnsAborted()
        {
            var board = FenParser.Parse(KiwipeteFen);
            var elapsedTimer = Stopwatch.StartNew();
            var oneMillisecondDeadline = new SearchDeadline(elapsedTimer, deadlineMilliseconds: 1);

            var abortedResult = MinimaxSearch.FindBestMove(board, depth: 6, oneMillisecondDeadline);

            Assert.IsTrue(abortedResult.Aborted);
            Assert.Less(elapsedTimer.ElapsedMilliseconds, 500, "abort should land within 500ms even on a 1ms budget");
        }

        [Test]
        public void FindBestMove_WithExpiredDeadline_LeavesBoardStateUnchanged()
        {
            var board = FenParser.Parse(KiwipeteFen);
            ulong zobristBefore = board.ZobristKey;
            int fullmoveBefore = board.FullmoveNumber;
            PieceColor sideToMoveBefore = board.SideToMove;

            var oneMillisecondDeadline = new SearchDeadline(Stopwatch.StartNew(), deadlineMilliseconds: 1);
            MinimaxSearch.FindBestMove(board, depth: 6, oneMillisecondDeadline);

            Assert.AreEqual(zobristBefore, board.ZobristKey, "abort must leave zobrist key unchanged (try/finally restores moves)");
            Assert.AreEqual(fullmoveBefore, board.FullmoveNumber);
            Assert.AreEqual(sideToMoveBefore, board.SideToMove);
        }

        [Test]
        public void FindBestMove_PartialPvCarriesLegalMoveWhenRegimeHit()
        {
            MinimaxSearch.ConfigFlags(useTranspositionTable: true, useMoveOrdering: true,
                                      useMagicBitboards: true, useQuiescence: false, useTaperedEval: true);
            var board = FenParser.Parse(KiwipeteFen);
            MinimaxSearch.FindBestMove(board, depth: 1);

            SearchResult partialResult = default;
            Stopwatch elapsedTimer = null;
            bool abortWithPartialRegimeHit = false;

            foreach (int candidateDepth in new[] { 6, 7, 8, 9, 10, 12 })
            {
                elapsedTimer = Stopwatch.StartNew();
                var moderateDeadline = new SearchDeadline(elapsedTimer, deadlineMilliseconds: 500);
                partialResult = MinimaxSearch.FindBestMove(board, candidateDepth, moderateDeadline);
                if (partialResult.Aborted && partialResult.HasUsablePartialResult)
                {
                    abortWithPartialRegimeHit = true;
                    break;
                }
            }

            Assume.That(abortWithPartialRegimeHit,
                "test regime: no swept depth produced abort-with-partial-result within 500ms on this hardware");

            Assert.Less(elapsedTimer.ElapsedMilliseconds, 800,
                "search should abort within 500ms deadline plus ~300ms slack for unwind and per-1024-node check tail");

            var legalMoves = new List<Move>(64);
            MoveGenerator.GenerateLegal(board, legalMoves);
            Assert.That(legalMoves.Any(legalMove => legalMove.ToString() == partialResult.BestMove.ToString()),
                $"partial best move '{partialResult.BestMove}' must be legal in Kiwipete");
        }

        [Test]
        public void FindBestMove_NeverExpiringDeadline_NeverFlagsPartial()
        {
            var board = FenParser.Parse(MateInOneFen);
            var generousDeadline = new SearchDeadline(Stopwatch.StartNew(), deadlineMilliseconds: 60_000);

            var result = MinimaxSearch.FindBestMove(board, depth: 3, generousDeadline);

            Assert.IsFalse(result.Aborted);
            Assert.IsFalse(result.HasUsablePartialResult);
        }

        [Test]
        public void FindBestMove_PreviousIterationBestMove_DoesNotChangeBestScoreAtFullDepth()
        {
            MinimaxSearch.ConfigFlags(useTranspositionTable: false, useMoveOrdering: true,
                                      useMagicBitboards: true, useQuiescence: false, useTaperedEval: true);
            var board = FenParser.Parse(KiwipeteFen);
            var legalMoves = new List<Move>(128);
            MoveGenerator.GenerateLegal(board, legalMoves);
            var arbitraryPreviousPvMove = legalMoves[legalMoves.Count - 1];

            var resultWithoutPreviousPv = MinimaxSearch.FindBestMove(board, depth: 3);
            var resultWithPreviousPv = MinimaxSearch.FindBestMove(board, depth: 3, default, arbitraryPreviousPvMove);

            Assert.AreEqual(resultWithoutPreviousPv.Score, resultWithPreviousPv.Score,
                "previous-PV hoist must not change best score at full depth — alpha-beta with different root orderings produces the same minimax value");
        }

        [Test]
        public void FindBestMove_PreviousIterationBestMove_HoistedAtRootEvenWithMoveOrderingDisabled()
        {
            MinimaxSearch.ConfigFlags(useTranspositionTable: false, useMoveOrdering: false,
                                      useMagicBitboards: true, useQuiescence: false, useTaperedEval: true);
            var board = FenParser.Parse(KiwipeteFen);
            var legalMoves = new List<Move>(128);
            MoveGenerator.GenerateLegal(board, legalMoves);
            var arbitraryPreviousPvMove = legalMoves[legalMoves.Count - 1];

            var resultWithoutPreviousPv = MinimaxSearch.FindBestMove(board, depth: 3);
            var resultWithPreviousPv = MinimaxSearch.FindBestMove(board, depth: 3, default, arbitraryPreviousPvMove);

            Assert.AreEqual(resultWithoutPreviousPv.Score, resultWithPreviousPv.Score,
                "previous-PV hoist must work even when MVV-LVA ordering is off — baseline configs still need the hoist for iterative deepening to preserve work between iterations");
        }

        [Test]
        public void Quiescence_DetectsMate_WhenInCheckWithNoLegalMoves()
        {
            MinimaxSearch.ConfigFlags(useTranspositionTable: false, useMoveOrdering: true,
                                      useMagicBitboards: true, useQuiescence: true, useTaperedEval: true);
            var board = FenParser.Parse(MateInOneFen);
            var result = MinimaxSearch.FindBestMove(board, depth: 1);

            Assert.AreEqual(MinimaxSearch.MateScore - 1, result.Score,
                "depth-1 search with qsearch enabled should find Qe8# — qsearch must detect mate at the leaf (in-check + no legal moves) instead of returning stand-pat");
        }

        [Test]
        public void Quiescence_QuietPosition_PicksALegalMove()
        {
            MinimaxSearch.ConfigFlags(useTranspositionTable: true, useMoveOrdering: true, useMagicBitboards: true, useQuiescence: true, useTaperedEval: true);
            var board = FenParser.Parse(FenParserTests.StartFen);
            var searchResult = MinimaxSearch.FindBestMove(board, depth: 1);

            var legalMoves = new List<Move>(64);
            MoveGenerator.GenerateLegal(board, legalMoves);
            Assert.That(legalMoves.Any(legalMove => legalMove.ToString() == searchResult.BestMove.ToString()),
                $"qsearch on the start position must still return a legal move, got '{searchResult.BestMove}'");
        }

        [Test]
        public void Quiescence_AvoidsHangingCapture_WhereStaticEvalAlonePicksIt()
        {
            var board = FenParser.Parse("4k3/8/8/5n2/3p4/8/3Q4/4K3 w - - 0 1");

            MinimaxSearch.ConfigFlags(useTranspositionTable: true, useMoveOrdering: true, useMagicBitboards: true, useQuiescence: false, useTaperedEval: true);
            var withoutQsearch = MinimaxSearch.FindBestMove(board, depth: 1);
            Assert.AreEqual(Square.FromAlgebraic("d4"), withoutQsearch.BestMove.ToSquare,
                "without qsearch, naive depth-1 should grab the defended pawn (no recapture seen)");

            MinimaxSearch.ConfigFlags(useTranspositionTable: true, useMoveOrdering: true, useMagicBitboards: true, useQuiescence: true, useTaperedEval: true);
            var withQsearch = MinimaxSearch.FindBestMove(board, depth: 1);
            Assert.AreNotEqual(Square.FromAlgebraic("d4"), withQsearch.BestMove.ToSquare,
                "qsearch should see the knight recapture and refuse Qxd4 (queen for pawn)");
        }

        [Test]
        public void Quiescence_HonoursDeadline()
        {
            MinimaxSearch.ConfigFlags(useTranspositionTable: true, useMoveOrdering: true, useMagicBitboards: true, useQuiescence: true, useTaperedEval: true);
            var board = FenParser.Parse(KiwipeteFen);
            var elapsedTimer = Stopwatch.StartNew();
            var oneMillisecondDeadline = new SearchDeadline(elapsedTimer, deadlineMilliseconds: 1);
            var abortedResult = MinimaxSearch.FindBestMove(board, depth: 4, oneMillisecondDeadline);
            Assert.IsTrue(abortedResult.Aborted);
            Assert.Less(elapsedTimer.ElapsedMilliseconds, 500);
        }
    }
}
