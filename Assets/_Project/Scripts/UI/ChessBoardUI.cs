using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using BoardGames.Games.Chess;

namespace BoardGames.UI
{
    public class ChessBoardUI : MonoBehaviour
    {
        private ChessEngine _engine;
        private Button[,] _cells = new Button[8, 8];
        private Image[,] _cellBgs = new Image[8, 8];
        private Text[,] _pieceTexts = new Text[8, 8];
        private Image[,] _pieceImages = new Image[8, 8];

        private (int x, int y)? _selected = null;
        private List<(int x, int y, bool isCastling, bool isEnPassant)> _legalMoves = new();

        private Text _turnText;
        private Text _statusText;
        private Text _modeBtnText;
        private GameObject _boardRoot;
        private GameObject _canvasGo;

        private bool _playVsAI = true;
        private bool _aiThinking = false;
        private readonly PieceColor _aiColor = PieceColor.Black;

        private readonly Color _lightColor = new Color(0.93f, 0.87f, 0.76f);
        private readonly Color _darkColor = new Color(0.45f, 0.34f, 0.25f);
        private readonly Color _selectColor = new Color(0.95f, 0.78f, 0.25f);
        private readonly Color _moveHintColor = new Color(0.32f, 0.72f, 0.38f);
        private readonly Color _captureHintColor = new Color(0.85f, 0.28f, 0.25f);

        private void Awake()
        {
            _engine = new ChessEngine();
            BuildUI();
            RefreshBoard();
        }

        private void OnEnable()
        {
            if (_canvasGo != null) _canvasGo.SetActive(true);
        }

        private void OnDisable()
        {
            _aiThinking = false;
            StopAllCoroutines();
            if (_canvasGo != null) _canvasGo.SetActive(false);
        }

        private void BuildUI()
        {
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }

            _canvasGo = new GameObject("ChessCanvas");
            var canvasGo = _canvasGo;
            var canvas = canvasGo.AddComponent<Canvas>();
            MobilePolish.ApplyTopSafeArea(canvasGo.GetComponent<RectTransform>(), 12f);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 1f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var bg = CreatePanel(canvasGo.transform, "Bg", Color.white); var bgSp = Resources.Load<Sprite>("Backgrounds/chess_bg"); if (bgSp != null) bg.GetComponent<Image>().sprite = bgSp; else bg.GetComponent<Image>().color = new Color(0.11f, 0.13f, 0.17f, 1f);
            StretchFull(bg.GetComponent<RectTransform>());

            _turnText = CreateText(canvasGo.transform, "TurnText", "Хід: БІЛІ", 48, FontStyle.Bold,
                new Vector2(0, 680), new Vector2(960, 90), new Color(0.96f, 0.92f, 0.78f));

            _statusText = CreateText(canvasGo.transform, "StatusText", "Оберіть фігуру", 34, FontStyle.Normal,
                new Vector2(0, 590), new Vector2(960, 70), new Color(0.75f, 0.80f, 0.86f));

            _boardRoot = CreatePanel(canvasGo.transform, "ChessBoard8x8", new Color(0.24f, 0.17f, 0.12f));
            var boardRt = _boardRoot.GetComponent<RectTransform>();
            boardRt.anchoredPosition = Vector2.zero;
            boardRt.sizeDelta = new Vector2(980, 980);

            var grid = _boardRoot.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(118, 118);
            grid.spacing = new Vector2(2, 2);
            grid.padding = new RectOffset(10, 10, 10, 10);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 8;

            for (int y = 7; y >= 0; y--)
            {
                for (int x = 0; x < 8; x++)
                {
                    int cx = x, cy = y;
                    var cellGo = new GameObject($"Cell_{x}_{y}");
                    cellGo.transform.SetParent(_boardRoot.transform, false);

                    var img = cellGo.AddComponent<Image>();
                    img.color = ((x + y) % 2 == 0) ? _darkColor : _lightColor;

                    var btn = cellGo.AddComponent<Button>();
                    btn.onClick.AddListener(() => OnCellClicked(cx, cy));

                    var pieceImgGo = new GameObject("PieceImg");
                    pieceImgGo.transform.SetParent(cellGo.transform, false);
                    var piRt = pieceImgGo.AddComponent<RectTransform>();
                    piRt.anchoredPosition = Vector2.zero;
                    piRt.sizeDelta = new Vector2(106, 106);
                    var pieceImg = pieceImgGo.AddComponent<Image>();
                    pieceImg.preserveAspect = true;
                    pieceImg.raycastTarget = false;
                    pieceImg.enabled = false;

                    var pieceTxt = CreateText(cellGo.transform, "Piece", "", 84, FontStyle.Normal,
                        Vector2.zero, new Vector2(118, 118), Color.white);
                    pieceTxt.raycastTarget = false;

                    _cells[x, y] = btn;
                    _cellBgs[x, y] = img;
                    _pieceImages[x, y] = pieceImg;
                    _pieceTexts[x, y] = pieceTxt;
                }
            }

            // Перемикач режиму (ШІ / 2 гравці)
            var modeBtnGo = CreateActionButton(canvasGo.transform, "BtnMode", "ШІ: УВІМК.", new Vector2(0, -560),
                new Color(0.25f, 0.40f, 0.56f), () =>
                {
                    _playVsAI = !_playVsAI;
                    _modeBtnText.text = _playVsAI ? "ШІ: УВІМК." : "2 ГРАВЦІ";
                    _statusText.text = _playVsAI ? "Режим: проти комп'ютера" : "Режим: 2 гравці на екрані";
                    if (_playVsAI && _engine.CurrentTurn == _aiColor && !_aiThinking)
                        StartCoroutine(AITurnRoutine());
                }, 460);
            _modeBtnText = modeBtnGo.GetComponentInChildren<Text>();

            CreateActionButton(canvasGo.transform, "BtnRestart", "НОВА ГРА", new Vector2(-240, -690),
                new Color(0.24f, 0.45f, 0.34f), () =>
                {
                    StopAllCoroutines();
                    _aiThinking = false;
                    _engine.SetupStandardPosition();
                    _selected = null;
                    _legalMoves.Clear();
                    _statusText.text = "Нова партія розпочата";
                    RefreshBoard();
                });

            CreateActionButton(canvasGo.transform, "BtnBack", "У МЕНЮ", new Vector2(240, -690),
                new Color(0.45f, 0.28f, 0.24f), () =>
                {
                    var menu = FindFirstObjectByType<MainMenuUI>(FindObjectsInactive.Include);
                    if (menu != null)
                    {
                        gameObject.SetActive(false);
                        menu.gameObject.SetActive(true);
                    }
                    else
                    {
                        _statusText.text = "Сцена меню не знайдена";
                    }
                });
        }

        private void OnCellClicked(int x, int y)
        {
            GameFeedback.PlayClick();
            if (_aiThinking) return;
            if (_playVsAI && _engine.CurrentTurn == _aiColor) return;

            if (_selected.HasValue)
            {
                var move = _legalMoves.Find(m => m.x == x && m.y == y);
                if (move != default)
                {
                    var chessMove = new ChessMove
                    {
                        FromX = _selected.Value.x,
                        FromY = _selected.Value.y,
                        ToX = move.x,
                        ToY = move.y,
                        IsCastling = move.isCastling,
                        IsEnPassant = move.isEnPassant,
                        Promotion = PieceType.Queen
                    };
                    if (_engine.TryApplyMove(chessMove))
                    {
                        _statusText.text = move.isCastling ? "Рокірування виконано" : "Хід виконано";
                        _selected = null;
                        _legalMoves.Clear();
                        RefreshBoard();

                        if (_playVsAI && _engine.CurrentTurn == _aiColor && gameObject.activeInHierarchy)
                            StartCoroutine(AITurnRoutine());
                        return;
                    }
                }
            }

            var piece = _engine.Board[x, y];
            if (piece.Type != PieceType.None && piece.Color == _engine.CurrentTurn)
            {
                _selected = (x, y);
                _legalMoves = GeneratePseudoLegalMoves(x, y);
                _statusText.text = _legalMoves.Count > 0 ? $"Доступно ходів: {_legalMoves.Count}" : "Немає ходів";
            }
            else
            {
                _selected = null;
                _legalMoves.Clear();
            }

            RefreshBoard();
        }

        private IEnumerator AITurnRoutine()
        {
            _aiThinking = true;
            _statusText.text = "Комп'ютер думає...";
            yield return new WaitForSeconds(0.55f);

            int bestScore = int.MinValue;
            var bestMoves = new List<ChessMove>();

            for (int y = 0; y < 8; y++)
            {
                for (int x = 0; x < 8; x++)
                {
                    var piece = _engine.Board[x, y];
                    if (piece.Type == PieceType.None || piece.Color != _aiColor) continue;

                    var moves = GeneratePseudoLegalMoves(x, y);
                    foreach (var m in moves)
                    {
                        int score = EvaluateMove(x, y, m.x, m.y, m.isEnPassant, piece.Type);
                        var candidate = new ChessMove
                        {
                            FromX = x,
                            FromY = y,
                            ToX = m.x,
                            ToY = m.y,
                            IsCastling = m.isCastling,
                            IsEnPassant = m.isEnPassant,
                            Promotion = PieceType.Queen
                        };

                        if (score > bestScore)
                        {
                            bestScore = score;
                            bestMoves.Clear();
                            bestMoves.Add(candidate);
                        }
                        else if (score == bestScore)
                        {
                            bestMoves.Add(candidate);
                        }
                    }
                }
            }

            if (bestMoves.Count == 0)
            {
                _statusText.text = "У комп'ютера немає доступних ходів";
                _aiThinking = false;
                yield break;
            }

            // Пробуємо найкращі ходи (на випадок, якщо хід не дозволений правилами шаху)
            int diff = GameStats.BotDifficulty;
        if (diff >= 2 && bestMoves.Count > 1)
        {
            bestMoves.Sort((a, b) =>
            {
                int centerA = (3 - Mathf.Abs(a.ToX - 3)) + (3 - Mathf.Abs(a.ToY - 3));
                int centerB = (3 - Mathf.Abs(b.ToX - 3)) + (3 - Mathf.Abs(b.ToY - 3));
                int scoreA = centerA * (diff >= 3 ? 2 : 1) + (7 - a.ToY);
                int scoreB = centerB * (diff >= 3 ? 2 : 1) + (7 - b.ToY);
                return scoreB.CompareTo(scoreA);
            });
        }

        for (int attempt = 0; attempt < 5 && bestMoves.Count > 0; attempt++)
            {
                int idx = (GameStats.BotDifficulty >= 2) ? 0 : Random.Range(0, bestMoves.Count);
                var chosen = bestMoves[idx];
                bestMoves.RemoveAt(idx);

                if (_engine.TryApplyMove(chosen))
                {
                    _statusText.text = chosen.IsCastling ? "Комп'ютер зробив рокірування" : "Комп'ютер походив";
                    RefreshBoard();
                    break;
                }
            }

            _aiThinking = false;
        }

        private int EvaluateMove(int fx, int fy, int tx, int ty, bool isEnPassant, PieceType moverType)
        {
            int score = 0;
            var target = _engine.Board[tx, ty];

            // Взяття фігур
            if (isEnPassant)
                score += 10;
            else if (target.Type != PieceType.None)
                score += GetPieceValue(target.Type) * 10;

            // Бонус за перетворення пішака у ферзя
            if (moverType == PieceType.Pawn && ty == 0)
                score += 80;

            // Бонус за контроль центру (d4, e4, d5, e5)
            if (tx >= 2 && tx <= 5 && ty >= 2 && ty <= 5)
                score += 4;
            if (tx >= 3 && tx <= 4 && ty >= 3 && ty <= 4)
                score += 4;

            // Невеликий бонус за просування чорних фігур уперед
            if (moverType == PieceType.Pawn)
                score += (7 - ty);

            // Невелика випадковість, щоб партії не були однаковими
            score += Random.Range(0, 3);
            return score;
        }

        private int GetPieceValue(PieceType type) => type switch
        {
            PieceType.Pawn => 1,
            PieceType.Knight => 3,
            PieceType.Bishop => 3,
            PieceType.Rook => 5,
            PieceType.Queen => 9,
            PieceType.King => 100,
            _ => 0
        };

        private List<(int x, int y, bool isCastling, bool isEnPassant)> GeneratePseudoLegalMoves(int x, int y)
        {
            var moves = new List<(int, int, bool, bool)>();
            var p = _engine.Board[x, y];
            if (p.Type == PieceType.None) return moves;

            switch (p.Type)
            {
                case PieceType.Pawn:
                    int dir = p.Color == PieceColor.White ? 1 : -1;
                    int startRow = p.Color == PieceColor.White ? 1 : 6;
                    if (InBounds(x, y + dir) && _engine.Board[x, y + dir].Type == PieceType.None)
                    {
                        moves.Add((x, y + dir, false, false));
                        if (y == startRow && _engine.Board[x, y + 2 * dir].Type == PieceType.None)
                            moves.Add((x, y + 2 * dir, false, false));
                    }
                    foreach (int side in new[] { -1, 1 })
                    {
                        int nx = x + side, ny = y + dir;
                        if (!InBounds(nx, ny)) continue;
                        var target = _engine.Board[nx, ny];
                        if (target.Type != PieceType.None && target.Color != p.Color)
                            moves.Add((nx, ny, false, false));
                        else if (_engine.EnPassantTarget == (nx, ny))
                            moves.Add((nx, ny, false, true));
                    }
                    break;

                case PieceType.Knight:
                    int[] kx = { -2, -2, -1, -1, 1, 1, 2, 2 };
                    int[] ky = { -1, 1, -2, 2, -2, 2, -1, 1 };
                    for (int i = 0; i < 8; i++)
                        TryAddStep(moves, x + kx[i], y + ky[i], p.Color);
                    break;

                case PieceType.Bishop:
                    AddSliding(moves, x, y, p.Color, new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) });
                    break;

                case PieceType.Rook:
                    AddSliding(moves, x, y, p.Color, new[] { (1, 0), (-1, 0), (0, 1), (0, -1) });
                    break;

                case PieceType.Queen:
                    AddSliding(moves, x, y, p.Color, new[] { (1, 1), (1, -1), (-1, 1), (-1, -1), (1, 0), (-1, 0), (0, 1), (0, -1) });
                    break;

                case PieceType.King:
                    for (int dx = -1; dx <= 1; dx++)
                        for (int dy = -1; dy <= 1; dy++)
                            if (dx != 0 || dy != 0)
                                TryAddStep(moves, x + dx, y + dy, p.Color);

                    if (_engine.CanCastle(p.Color, true)) moves.Add((6, y, true, false));
                    if (_engine.CanCastle(p.Color, false)) moves.Add((2, y, true, false));
                    break;
            }

            return moves;
        }

        private void AddSliding(List<(int, int, bool, bool)> moves, int x, int y, PieceColor color, (int dx, int dy)[] dirs)
        {
            foreach (var d in dirs)
            {
                int nx = x + d.dx, ny = y + d.dy;
                while (InBounds(nx, ny))
                {
                    var target = _engine.Board[nx, ny];
                    if (target.Type == PieceType.None)
                    {
                        moves.Add((nx, ny, false, false));
                    }
                    else
                    {
                        if (target.Color != color) moves.Add((nx, ny, false, false));
                        break;
                    }
                    nx += d.dx;
                    ny += d.dy;
                }
            }
        }

        private void TryAddStep(List<(int, int, bool, bool)> moves, int nx, int ny, PieceColor color)
        {
            if (!InBounds(nx, ny)) return;
            var target = _engine.Board[nx, ny];
            if (target.Type == PieceType.None || target.Color != color)
                moves.Add((nx, ny, false, false));
        }

        private void RefreshBoard()
        {
            _turnText.text = _engine.CurrentTurn == PieceColor.White ? "Хід: БІЛІ" : "Хід: ЧОРНІ";

            for (int y = 0; y < 8; y++)
            {
                for (int x = 0; x < 8; x++)
                {
                    Color baseCol = ((x + y) % 2 == 0) ? _darkColor : _lightColor;
                    if (_selected.HasValue && _selected.Value.x == x && _selected.Value.y == y)
                        baseCol = _selectColor;
                    else
                    {
                        var hint = _legalMoves.Find(m => m.x == x && m.y == y);
                        if (hint != default)
                        {
                            bool isCap = _engine.Board[x, y].Type != PieceType.None || hint.isEnPassant;
                            baseCol = isCap ? _captureHintColor : _moveHintColor;
                        }
                    }
                    _cellBgs[x, y].color = baseCol;

                    var p = _engine.Board[x, y];
                    var txt = _pieceTexts[x, y];
                    var pImg = _pieceImages[x, y];

                    if (p.Type == PieceType.None)
                    {
                        txt.text = "";
                        pImg.enabled = false;
                        GameFeedback.SetScale(pImg.transform, false);
                    }
                    else
                    {
                        string colorName = p.Color == PieceColor.White ? "white" : "black";
                        string typeName = p.Type.ToString().ToLower();
                        var sp = Resources.Load<Sprite>($"Chess/{colorName}_{typeName}");
                        if (sp != null)
                        {
                            pImg.sprite = sp;
                            pImg.enabled = true;
                            bool isSel = _selected.HasValue && _selected.Value.x == x && _selected.Value.y == y;
                            GameFeedback.SetScale(pImg.transform, isSel);
                            txt.text = "";
                        }
                        else
                        {
                            pImg.enabled = false;
                        GameFeedback.SetScale(pImg.transform, false);
                            txt.text = GetPieceSymbol(p);
                            txt.color = p.Color == PieceColor.White ? new Color(0.99f, 0.98f, 0.94f) : new Color(0.10f, 0.10f, 0.12f);
                        }
                    }
                }
            }
        }

        private string GetPieceSymbol(ChessPiece p)
        {
            if (p.Type == PieceType.None) return "";
            return p.Type switch
            {
                PieceType.King => p.Color == PieceColor.White ? "♔" : "♚",
                PieceType.Queen => p.Color == PieceColor.White ? "♕" : "♛",
                PieceType.Rook => p.Color == PieceColor.White ? "♖" : "♜",
                PieceType.Bishop => p.Color == PieceColor.White ? "♗" : "♝",
                PieceType.Knight => p.Color == PieceColor.White ? "♘" : "♞",
                PieceType.Pawn => p.Color == PieceColor.White ? "♙" : "♟",
                _ => ""
            };
        }

        private bool InBounds(int x, int y) => x >= 0 && x < 8 && y >= 0 && y < 8;

        private GameObject CreatePanel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            return go;
        }

        private Text CreateText(Transform parent, string name, string content, int fontSize,
            FontStyle style, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var txt = go.AddComponent<Text>();
            txt.text = content;
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = color;
            return txt;
        }

        private GameObject CreateActionButton(Transform parent, string name, string label, Vector2 pos,
            Color bgColor, UnityEngine.Events.UnityAction onClick, float width = 420)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(width, 105);
            var img = go.AddComponent<Image>();
            img.color = bgColor;
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);
            CreateText(go.transform, "Label", label, 34, FontStyle.Bold,
                Vector2.zero, new Vector2(width - 20, 90), Color.white);
            return go;
        }

        private void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}