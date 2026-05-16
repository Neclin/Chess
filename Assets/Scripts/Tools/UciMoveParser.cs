using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Moves;

namespace Chess.Tools
{
    public static class UciMoveParser
    {
        public static bool TryParseUciMove(BoardState board, string uciMove, out Move parsedMove)
        {
            parsedMove = default;
            if (string.IsNullOrEmpty(uciMove) || uciMove.Length < 4)
                return false;

            int fromSquare = Square.FromAlgebraic(uciMove.Substring(0, 2));
            int toSquare = Square.FromAlgebraic(uciMove.Substring(2, 2));
            PieceType requestedPromotionPiece = uciMove.Length >= 5
                ? PromotionPieceFromChar(uciMove[4])
                : PieceType.None;

            var legalMoves = new List<Move>(64);
            MoveGenerator.GenerateLegal(board, legalMoves);
            foreach (Move candidateMove in legalMoves)
            {
                if (candidateMove.FromSquare != fromSquare) continue;
                if (candidateMove.ToSquare != toSquare) continue;
                if (candidateMove.IsPromotion && candidateMove.PromotionPiece != requestedPromotionPiece) continue;
                parsedMove = candidateMove;
                return true;
            }
            return false;
        }

        private static PieceType PromotionPieceFromChar(char promotionChar) => promotionChar switch
        {
            'q' => PieceType.Queen,
            'r' => PieceType.Rook,
            'b' => PieceType.Bishop,
            'n' => PieceType.Knight,
            _ => PieceType.None
        };
    }
}
