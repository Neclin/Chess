using NUnit.Framework;
using Chess.Core.Board;
using Chess.Core.Search;

namespace Chess.Core.Tests
{
    public class PieceSquareTablesTests
    {
        [Test]
        public void AllTables_HaveExactlySixtyFourEntries()
        {
            Assert.AreEqual(64, PieceSquareTables.PawnMiddlegameTable.Length);
            Assert.AreEqual(64, PieceSquareTables.PawnEndgameTable.Length);
            Assert.AreEqual(64, PieceSquareTables.KnightMiddlegameTable.Length);
            Assert.AreEqual(64, PieceSquareTables.KnightEndgameTable.Length);
            Assert.AreEqual(64, PieceSquareTables.BishopMiddlegameTable.Length);
            Assert.AreEqual(64, PieceSquareTables.BishopEndgameTable.Length);
            Assert.AreEqual(64, PieceSquareTables.RookMiddlegameTable.Length);
            Assert.AreEqual(64, PieceSquareTables.RookEndgameTable.Length);
            Assert.AreEqual(64, PieceSquareTables.QueenMiddlegameTable.Length);
            Assert.AreEqual(64, PieceSquareTables.QueenEndgameTable.Length);
            Assert.AreEqual(64, PieceSquareTables.KingMiddlegameTable.Length);
            Assert.AreEqual(64, PieceSquareTables.KingEndgameTable.Length);
        }

        [Test]
        public void KingTable_MiddlegameRewardsCorner_EndgameRewardsCentre()
        {
            int kingMiddlegameAtG1 = PieceSquareTables.KingMiddlegameTable[Square.FromAlgebraic("g1")];
            int kingMiddlegameAtE4 = PieceSquareTables.KingMiddlegameTable[Square.FromAlgebraic("e4")];
            Assert.Greater(kingMiddlegameAtG1, kingMiddlegameAtE4, "king should prefer corner in middlegame");

            int kingEndgameAtG1 = PieceSquareTables.KingEndgameTable[Square.FromAlgebraic("g1")];
            int kingEndgameAtE4 = PieceSquareTables.KingEndgameTable[Square.FromAlgebraic("e4")];
            Assert.Greater(kingEndgameAtE4, kingEndgameAtG1, "king should prefer centre in endgame");
        }

        [Test]
        public void KnightTable_PrefersCentreOverCornerInBothPhases()
        {
            int knightMiddlegameAtE4 = PieceSquareTables.KnightMiddlegameTable[Square.FromAlgebraic("e4")];
            int knightMiddlegameAtA1 = PieceSquareTables.KnightMiddlegameTable[Square.FromAlgebraic("a1")];
            Assert.Greater(knightMiddlegameAtE4, knightMiddlegameAtA1);

            int knightEndgameAtE4 = PieceSquareTables.KnightEndgameTable[Square.FromAlgebraic("e4")];
            int knightEndgameAtA1 = PieceSquareTables.KnightEndgameTable[Square.FromAlgebraic("a1")];
            Assert.Greater(knightEndgameAtE4, knightEndgameAtA1);
        }

        [Test]
        public void PawnEndgameTable_RewardsAdvancedPawnsMoreThanMiddlegameTable()
        {
            int pawnMiddlegameAtA7 = PieceSquareTables.PawnMiddlegameTable[Square.FromAlgebraic("a7")];
            int pawnEndgameAtA7    = PieceSquareTables.PawnEndgameTable[Square.FromAlgebraic("a7")];
            Assert.Greater(pawnEndgameAtA7, pawnMiddlegameAtA7, "endgame pawns close to promotion should score higher than in middlegame");
        }

        [Test]
        public void PawnTables_HaveZeroOnFirstAndEighthRanks()
        {
            for (int fileIndex = 0; fileIndex < 8; fileIndex++)
            {
                Assert.AreEqual(0, PieceSquareTables.PawnMiddlegameTable[fileIndex]);
                Assert.AreEqual(0, PieceSquareTables.PawnMiddlegameTable[56 + fileIndex]);
                Assert.AreEqual(0, PieceSquareTables.PawnEndgameTable[fileIndex]);
                Assert.AreEqual(0, PieceSquareTables.PawnEndgameTable[56 + fileIndex]);
            }
        }

        [Test]
        public void MiddlegameTableForPieceType_ReturnsMatchingTable()
        {
            Assert.AreSame(PieceSquareTables.PawnMiddlegameTable,   PieceSquareTables.MiddlegameTableForPieceType(PieceType.Pawn));
            Assert.AreSame(PieceSquareTables.KnightMiddlegameTable, PieceSquareTables.MiddlegameTableForPieceType(PieceType.Knight));
            Assert.AreSame(PieceSquareTables.BishopMiddlegameTable, PieceSquareTables.MiddlegameTableForPieceType(PieceType.Bishop));
            Assert.AreSame(PieceSquareTables.RookMiddlegameTable,   PieceSquareTables.MiddlegameTableForPieceType(PieceType.Rook));
            Assert.AreSame(PieceSquareTables.QueenMiddlegameTable,  PieceSquareTables.MiddlegameTableForPieceType(PieceType.Queen));
            Assert.AreSame(PieceSquareTables.KingMiddlegameTable,   PieceSquareTables.MiddlegameTableForPieceType(PieceType.King));
        }

        [Test]
        public void EndgameTableForPieceType_ReturnsMatchingTable()
        {
            Assert.AreSame(PieceSquareTables.PawnEndgameTable,   PieceSquareTables.EndgameTableForPieceType(PieceType.Pawn));
            Assert.AreSame(PieceSquareTables.KnightEndgameTable, PieceSquareTables.EndgameTableForPieceType(PieceType.Knight));
            Assert.AreSame(PieceSquareTables.BishopEndgameTable, PieceSquareTables.EndgameTableForPieceType(PieceType.Bishop));
            Assert.AreSame(PieceSquareTables.RookEndgameTable,   PieceSquareTables.EndgameTableForPieceType(PieceType.Rook));
            Assert.AreSame(PieceSquareTables.QueenEndgameTable,  PieceSquareTables.EndgameTableForPieceType(PieceType.Queen));
            Assert.AreSame(PieceSquareTables.KingEndgameTable,   PieceSquareTables.EndgameTableForPieceType(PieceType.King));
        }
    }
}
