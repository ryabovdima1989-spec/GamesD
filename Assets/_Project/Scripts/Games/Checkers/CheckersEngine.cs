using System.Collections.Generic;

namespace BoardGames.Games.Checkers
{
    public enum CheckerColor { White, Black }
    public enum CheckerType { None, Man, King }

    public struct CheckerPiece
    {
        public CheckerType Type;
        public CheckerColor Color;
    }

    public class CheckersEngine
    {
        public CheckerPiece[,] Board { get; private set; } = new CheckerPiece[8, 8];
        public CheckerColor CurrentTurn { get; private set; } = CheckerColor.White;
        private int _movesWithoutCaptureOrMan = 0;
        private int _threeKingsVsOneMoves = 0;
        private readonly Dictionary<string, int> _positionCounts = new();

        public CheckersEngine() => SetupBoard();

        public void SetupBoard()
        {
            Board = new CheckerPiece[8, 8];
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                {
                    if ((x + y) % 2 == 0) continue;
                    if (y < 3) Board[x, y] = new CheckerPiece { Type = CheckerType.Man, Color = CheckerColor.White };
                    else if (y > 4) Board[x, y] = new CheckerPiece { Type = CheckerType.Man, Color = CheckerColor.Black };
                }
            CurrentTurn = CheckerColor.White;
            _movesWithoutCaptureOrMan = 0;
            _threeKingsVsOneMoves = 0;
            _positionCounts.Clear();
        }

        public bool CheckPromotionDuringCapture(int x, int y, CheckerColor color)
        {
            int promoRow = color == CheckerColor.White ? 7 : 0;
            if (y == promoRow && Board[x, y].Type == CheckerType.Man)
            {
                Board[x, y] = new CheckerPiece { Type = CheckerType.King, Color = color };
                return true;
            }
            return false;
        }

        public bool IsDrawByRules(int whiteKings, int whiteMen, int blackKings, int blackMen)
        {
            if (_movesWithoutCaptureOrMan >= 30) return true;
            if ((whiteKings >= 3 && whiteMen == 0 && blackKings == 1 && blackMen == 0) ||
                (blackKings >= 3 && blackMen == 0 && whiteKings == 1 && whiteMen == 0))
                if (_threeKingsVsOneMoves >= 30) return true;

            foreach (var count in _positionCounts.Values)
                if (count >= 3) return true;
            return false;
        }

        public void RegisterMoveResult(bool wasCapture, bool wasManMove, string boardHash)
        {
            _movesWithoutCaptureOrMan = (wasCapture || wasManMove) ? 0 : _movesWithoutCaptureOrMan + 1;
            if (!_positionCounts.ContainsKey(boardHash)) _positionCounts[boardHash] = 0;
            _positionCounts[boardHash]++;
            CurrentTurn = CurrentTurn == CheckerColor.White ? CheckerColor.Black : CheckerColor.White;
        }
    }
}
