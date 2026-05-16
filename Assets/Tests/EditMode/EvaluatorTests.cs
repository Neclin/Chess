using NUnit.Framework;
using Chess.Core.Board;
using Chess.Core.Search;

namespace Chess.Core.Tests
{
    public class EvaluatorTests
    {
        [SetUp]
        public void EnableTaperedEvaluator()
        {
            MinimaxSearch.ConfigFlags(useTranspositionTable: true, useMoveOrdering: true, useMagicBitboards: true, useQuiescence: true, useTaperedEval: true);
        }

        [TearDown]
        public void RestoreDefaultSearchFlags()
        {
            MinimaxSearch.ConfigFlags(useTranspositionTable: true, useMoveOrdering: true, useMagicBitboards: true, useQuiescence: true, useTaperedEval: true);
        }

        [Test]
        public void StartPosition_IsApproximatelyZero()
        {
            var board = FenParser.Parse(FenParserTests.StartFen);
            Assert.That(System.Math.Abs(Evaluator.Evaluate(board)), Is.LessThan(50));
        }

        [Test]
        public void ExtraQueen_FavoursWhiteWhenWhiteToMove()
        {
            var board = FenParser.Parse("4k3/8/8/8/8/8/8/3QK3 w - - 0 1");
            Assert.That(Evaluator.Evaluate(board), Is.GreaterThan(800));
        }

        [Test]
        public void ExtraQueen_FavoursBlackWhenWhiteToMove()
        {
            var board = FenParser.Parse("3qk3/8/8/8/8/8/8/4K3 w - - 0 1");
            Assert.That(Evaluator.Evaluate(board), Is.LessThan(-800));
        }

        [Test]
        public void Evaluate_FlipsSign_WhenSideToMoveFlips()
        {
            var board = FenParser.Parse("4k3/8/8/8/8/8/8/3QK3 w - - 0 1");
            int scoreWithWhiteToMove = Evaluator.Evaluate(board);
            board.SideToMove = PieceColor.Black;
            int scoreWithBlackToMove = Evaluator.Evaluate(board);
            Assert.AreEqual(scoreWithWhiteToMove, -scoreWithBlackToMove);
        }

        [Test]
        public void KnightInCenter_ScoresHigherThanKnightOnRim()
        {
            var withCenterKnight = FenParser.Parse("4k3/8/8/8/4N3/8/8/4K3 w - - 0 1");
            var withRimKnight = FenParser.Parse("4k3/8/8/8/8/8/8/N3K3 w - - 0 1");
            Assert.That(Evaluator.Evaluate(withCenterKnight), Is.GreaterThan(Evaluator.Evaluate(withRimKnight)));
        }

        [Test]
        public void TaperedEvaluation_SymmetricKingAndKing_IsZero()
        {
            var board = FenParser.Parse("8/8/4k3/8/8/4K3/8/8 w - - 0 1");
            Assert.AreEqual(0, Evaluator.Evaluate(board));
        }

        [Test]
        public void TaperedEvaluation_PrefersCentralKingOverCorneredKingInEndgame()
        {
            int centralWhiteKingScore  = Evaluator.Evaluate(FenParser.Parse("k7/8/8/8/8/4K3/8/8 w - - 0 1"));
            int corneredWhiteKingScore = Evaluator.Evaluate(FenParser.Parse("k7/8/8/8/8/8/8/7K w - - 0 1"));
            Assert.Greater(centralWhiteKingScore, corneredWhiteKingScore);
        }

        [Test]
        public void TaperedEvaluation_InterpolatesBetweenMiddlegameAndEndgameTables()
        {
            var middlegamePosition = FenParser.Parse(FenParserTests.StartFen);
            var endgamePosition    = FenParser.Parse("4k3/8/8/8/8/8/8/4K3 w - - 0 1");

            int middlegamePhase = GamePhase.Compute(middlegamePosition);
            int endgamePhase    = GamePhase.Compute(endgamePosition);

            Assert.AreEqual(GamePhase.MaximumPhase, middlegamePhase);
            Assert.AreEqual(0, endgamePhase);
        }

        [Test]
        public void LegacyEvaluator_IsUsedWhenTaperedEvalFlagIsDisabled()
        {
            MinimaxSearch.ConfigFlags(useTranspositionTable: true, useMoveOrdering: true, useMagicBitboards: true, useQuiescence: true, useTaperedEval: false);

            var positionWhereTablesDiffer = FenParser.Parse("k7/8/8/8/8/4K3/8/8 w - - 0 1");
            int legacyScore = Evaluator.Evaluate(positionWhereTablesDiffer);

            MinimaxSearch.ConfigFlags(useTranspositionTable: true, useMoveOrdering: true, useMagicBitboards: true, useQuiescence: true, useTaperedEval: true);
            int taperedScore = Evaluator.Evaluate(positionWhereTablesDiffer);

            Assert.AreNotEqual(legacyScore, taperedScore, "tapered and legacy evaluators should diverge on positions where their tables differ");
        }
    }
}
