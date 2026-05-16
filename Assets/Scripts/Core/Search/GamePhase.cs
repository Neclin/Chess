using Chess.Core.Board;

namespace Chess.Core.Search
{
    public static class GamePhase
    {
        public const int MaximumPhase = 256;

        private const int PhaseUnitsPerKnight = 1;
        private const int PhaseUnitsPerBishop = 1;
        private const int PhaseUnitsPerRook = 2;
        private const int PhaseUnitsPerQueen = 4;

        private const int PhaseUnitsTotalAtStartingPosition =
              4 * PhaseUnitsPerKnight
            + 4 * PhaseUnitsPerBishop
            + 4 * PhaseUnitsPerRook
            + 2 * PhaseUnitsPerQueen;

        public static int Compute(BoardState board)
        {
            int phaseUnitsRemaining = 0;
            for (int colorIndex = 0; colorIndex < 2; colorIndex++)
            {
                PieceColor pieceColor = (PieceColor)colorIndex;
                phaseUnitsRemaining += Bitboard.CountSetBits(board.BitboardFor(PieceType.Knight, pieceColor)) * PhaseUnitsPerKnight;
                phaseUnitsRemaining += Bitboard.CountSetBits(board.BitboardFor(PieceType.Bishop, pieceColor)) * PhaseUnitsPerBishop;
                phaseUnitsRemaining += Bitboard.CountSetBits(board.BitboardFor(PieceType.Rook,   pieceColor)) * PhaseUnitsPerRook;
                phaseUnitsRemaining += Bitboard.CountSetBits(board.BitboardFor(PieceType.Queen,  pieceColor)) * PhaseUnitsPerQueen;
            }
            if (phaseUnitsRemaining > PhaseUnitsTotalAtStartingPosition)
                phaseUnitsRemaining = PhaseUnitsTotalAtStartingPosition;
            return phaseUnitsRemaining * MaximumPhase / PhaseUnitsTotalAtStartingPosition;
        }
    }
}
