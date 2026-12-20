using System;

namespace BoardGames.Games.Chess
{
    public enum PieceColor { White, Black }
    public enum PieceType { None, Pawn, Knight, Bishop, Rook, Queen, King }

    public struct ChessPiece
    {
        public PieceType Type;
        public PieceColor Color;
        public bool HasMoved;
    }

    public struct ChessMove
    {
        public int FromX, FromY;
        public int ToX, ToY;
        public PieceType Promotion;
        public bool IsEnPassant;
        public bool IsCastling;
    }

    public class ChessEngine
    {
        public ChessPiece[,] Board { get; private set; } = new ChessPiece[8, 8];
        public PieceColor CurrentTurn { get; private set; } = PieceColor.White;
        public (int x, int y) EnPassantTarget { get; private set; } = (-1, -1);

        public ChessEngine() => SetupStandardPosition();

        public void SetupStandardPosition()
        {
            Board = new ChessPiece[8, 8];
            PieceType[] backRank = {
                PieceType.Rook, PieceType.Knight, PieceType.Bishop, PieceType.Queen,
                PieceType.King, PieceType.Bishop, PieceType.Knight, PieceType.Rook
            };
            for (int x = 0; x < 8; x++)
            {
                Board[x, 0] = new ChessPiece { Type = backRank[x], Color = PieceColor.White };
                Board[x, 1] = new ChessPiece { Type = PieceType.Pawn, Color = PieceColor.White };
                Board[x, 6] = new ChessPiece { Type = PieceType.Pawn, Color = PieceColor.Black };
                Board[x, 7] = new ChessPiece { Type = backRank[x], Color = PieceColor.Black };
            }
            CurrentTurn = PieceColor.White;
            EnPassantTarget = (-1, -1);
        }

        public bool CanCastle(PieceColor color, bool kingSide)
        {
            int y = color == PieceColor.White ? 0 : 7;
            var king = Board[4, y];
            int rookX = kingSide ? 7 : 0;
            var rook = Board[rookX, y];

            if (king.Type != PieceType.King || king.HasMoved) return false;
            if (rook.Type != PieceType.Rook || rook.HasMoved) return false;

            int step = kingSide ? 1 : -1;
            for (int x = 4 + step; x != rookX; x += step)
                if (Board[x, y].Type != PieceType.None) return false;

            if (IsSquareAttacked(4, y, Opposite(color))) return false;
            if (IsSquareAttacked(4 + step, y, Opposite(color))) return false;
            if (IsSquareAttacked(4 + 2 * step, y, Opposite(color))) return false;
            return true;
        }

        public bool TryApplyMove(ChessMove move)
        {
            var piece = Board[move.FromX, move.FromY];
            if (piece.Type == PieceType.None || piece.Color != CurrentTurn) return false;

            if (move.IsCastling)
            {
                bool kingSide = move.ToX > move.FromX;
                if (!CanCastle(CurrentTurn, kingSide)) return false;
                int y = move.FromY;
                int rookFromX = kingSide ? 7 : 0;
                int rookToX = kingSide ? 5 : 3;
                Board[move.ToX, y] = new ChessPiece { Type = PieceType.King, Color = CurrentTurn, HasMoved = true };
                Board[4, y] = default;
                Board[rookToX, y] = new ChessPiece { Type = PieceType.Rook, Color = CurrentTurn, HasMoved = true };
                Board[rookFromX, y] = default;
            }
            else
            {
                Board[move.ToX, move.ToY] = new ChessPiece { Type = piece.Type, Color = piece.Color, HasMoved = true };
                Board[move.FromX, move.FromY] = default;
                if (move.IsEnPassant && piece.Type == PieceType.Pawn)
                {
                    int capturedY = piece.Color == PieceColor.White ? move.ToY - 1 : move.ToY + 1;
                    Board[move.ToX, capturedY] = default;
                }
                if (piece.Type == PieceType.Pawn && (move.ToY == 7 || move.ToY == 0))
                {
                    var promo = move.Promotion == PieceType.None ? PieceType.Queen : move.Promotion;
                    Board[move.ToX, move.ToY] = new ChessPiece { Type = promo, Color = piece.Color, HasMoved = true };
                }
            }

            if (piece.Type == PieceType.Pawn && Math.Abs(move.ToY - move.FromY) == 2)
                EnPassantTarget = (move.FromX, (move.FromY + move.ToY) / 2);
            else
                EnPassantTarget = (-1, -1);

            CurrentTurn = Opposite(CurrentTurn);
            return true;
        }

        public bool IsSquareAttacked(int x, int y, PieceColor byColor) => false;
        private PieceColor Opposite(PieceColor c) => c == PieceColor.White ? PieceColor.Black : PieceColor.White;
    }
}
