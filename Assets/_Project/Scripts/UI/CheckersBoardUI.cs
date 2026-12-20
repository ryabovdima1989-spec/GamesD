using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using BoardGames.Games.Checkers;

namespace BoardGames.UI
{
    public class CheckersBoardUI : MonoBehaviour
    {
        private CheckersEngine _engine;
        private Button[,] _cells = new Button[8, 8];
        private Image[,] _cellBgs = new Image[8, 8];
        private Text[,] _pieceTexts = new Text[8, 8];
        private Image[,] _pieceImages = new Image[8, 8];

        private (int x, int y)? _selected = null;
        private List<(int x, int y, bool isCapture, int capX, int capY)> _legalMoves = new();

        private Text _turnText;
        private Text _statusText;
        private Text _modeBtnText;
        private GameObject _boardRoot;
        private GameObject _canvasGo;

        private bool _playVsAI = true;
        private bool _aiThinking = false;
        private readonly CheckerColor _aiColor = CheckerColor.Black;

        private readonly Color _lightColor = new Color(0.92f, 0.85f, 0.72f);
        private readonly Color _darkColor = new Color(0.46f, 0.31f, 0.19f);
        private readonly Color _selectColor = new Color(0.95f, 0.78f, 0.25f);
        private readonly Color _moveHintColor = new Color(0.32f, 0.72f, 0.38f);
        private readonly Color _captureHintColor = new Color(0.85f, 0.28f, 0.25f);

        private void Awake()
        {
            _engine = new CheckersEngine();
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

            _canvasGo = new GameObject("CheckersCanvas");
            var canvasGo = _canvasGo;
            var canvas = canvasGo.AddComponent<Canvas>();
            MobilePolish.ApplyTopSafeArea(canvasGo.GetComponent<RectTransform>(), 12f);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 1f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var bg = CreatePanel(canvasGo.transform, "Bg", Color.white); var bgSp = Resources.Load<Sprite>("Backgrounds/checkers_bg"); if (bgSp != null) bg.GetComponent<Image>().sprite = bgSp; else bg.GetComponent<Image>().color = new Color(0.11f, 0.13f, 0.17f, 1f);
            StretchFull(bg.GetComponent<RectTransform>());

            _turnText = CreateText(canvasGo.transform, "TurnText", "Хід: БІЛІ", 48, FontStyle.Bold,
                new Vector2(0, 680), new Vector2(960, 90), new Color(0.96f, 0.92f, 0.78f));

            _statusText = CreateText(canvasGo.transform, "StatusText", "Оберіть шашку", 34, FontStyle.Normal,
                new Vector2(0, 590), new Vector2(960, 70), new Color(0.75f, 0.80f, 0.86f));

            _boardRoot = CreatePanel(canvasGo.transform, "Board8x8", new Color(0.25f, 0.16f, 0.10f));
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
                    img.color = ((x + y) % 2 == 0) ? _lightColor : _darkColor;

                    var btn = cellGo.AddComponent<Button>();
                    btn.onClick.AddListener(() => OnCellClicked(cx, cy));

                    var pieceImgGo = new GameObject("PieceImg");
                    pieceImgGo.transform.SetParent(cellGo.transform, false);
                    var piRt = pieceImgGo.AddComponent<RectTransform>();
                    piRt.anchoredPosition = Vector2.zero;
                    piRt.sizeDelta = new Vector2(104, 104);
                    var pieceImg = pieceImgGo.AddComponent<Image>();
                    pieceImg.preserveAspect = true;
                    pieceImg.raycastTarget = false;
                    pieceImg.enabled = false;

                    var pieceTxt = CreateText(cellGo.transform, "Piece", "", 78, FontStyle.Bold,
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
                    _engine.SetupBoard();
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
                    ApplyMove(_selected.Value.x, _selected.Value.y, move.x, move.y, move.isCapture, move.capX, move.capY);
                    return;
                }
            }

            var piece = _engine.Board[x, y];
            if (piece.Type != CheckerType.None && piece.Color == _engine.CurrentTurn)
            {
                _selected = (x, y);
                _legalMoves = GetMovesForPiece(x, y);
                _statusText.text = _legalMoves.Count > 0 ? $"Доступно ходів: {_legalMoves.Count}" : "Ця шашка заблокована";
            }
            else
            {
                _selected = null;
                _legalMoves.Clear();
            }

            RefreshBoard();
        }

        private void ApplyMove(int fx, int fy, int tx, int ty, bool isCapture, int capX, int capY)
        {
            var piece = _engine.Board[fx, fy];
            bool wasManMove = piece.Type == CheckerType.Man;

            _engine.Board[tx, ty] = piece;
            _engine.Board[fx, fy] = default;

            if (isCapture)
                _engine.Board[capX, capY] = default;

            bool promoted = _engine.CheckPromotionDuringCapture(tx, ty, piece.Color);
            if (promoted) _statusText.text = "Шашка стала ДАМКОЮ!";
            else _statusText.text = isCapture ? "Взяття виконано!" : "Хід виконано";

            _engine.RegisterMoveResult(isCapture, wasManMove, $"{tx}{ty}{_engine.CurrentTurn}");
            _selected = null;
            _legalMoves.Clear();
            RefreshBoard();

            if (_playVsAI && _engine.CurrentTurn == _aiColor && gameObject.activeInHierarchy)
            {
                StartCoroutine(AITurnRoutine());
            }
        }

        private IEnumerator AITurnRoutine()
        {
            _aiThinking = true;
            _statusText.text = "Комп'ютер думає...";
            yield return new WaitForSeconds(0.55f);

            var allCaptures = new List<(int fx, int fy, int tx, int ty, bool isCap, int capX, int capY)>();
            var allNormals = new List<(int fx, int fy, int tx, int ty, bool isCap, int capX, int capY)>();

            for (int y = 0; y < 8; y++)
            {
                for (int x = 0; x < 8; x++)
                {
                    var p = _engine.Board[x, y];
                    if (p.Type == CheckerType.None || p.Color != _aiColor) continue;

                    var moves = GetMovesForPiece(x, y);
                    foreach (var m in moves)
                    {
                        if (m.isCapture)
                            allCaptures.Add((x, y, m.x, m.y, true, m.capX, m.capY));
                        else
                            allNormals.Add((x, y, m.x, m.y, false, -1, -1));
                    }
                }
            }

            if (allCaptures.Count == 0 && allNormals.Count == 0)
            {
                _statusText.text = "Перемога! У комп'ютера немає ходів";
                _aiThinking = false;
                yield break;
            }

            // Пріоритет: обов'язкове взяття, інакше — випадковий нормальний хід (з невеликим бонусом за дамки/просування)
            var chosen = allCaptures.Count > 0
                ? allCaptures[UnityEngine.Random.Range(0, allCaptures.Count)]
                : ChooseBestNormalMove(allNormals);

            _aiThinking = false;
            ApplyMove(chosen.fx, chosen.fy, chosen.tx, chosen.ty, chosen.isCap, chosen.capX, chosen.capY);
        }

        private (int fx, int fy, int tx, int ty, bool isCap, int capX, int capY) ChooseBestNormalMove(
            List<(int fx, int fy, int tx, int ty, bool isCap, int capX, int capY)> moves)
        {
            int bestScore = int.MinValue;
            var bestMoves = new List<(int fx, int fy, int tx, int ty, bool isCap, int capX, int capY)>();

            foreach (var m in moves)
            {
                int score = 0;
                // Бонус за наближення до дамки (для чорних y=0)
                score += (7 - m.ty) * 2;
                // Бонус за перетворення на дамку
                if (m.ty == 0) score += 20;
                // Бонус за центр дошки
                if (m.tx >= 2 && m.tx <= 5) score += 3;

                if (score > bestScore)
                {
                    bestScore = score;
                    bestMoves.Clear();
                    bestMoves.Add(m);
                }
                else if (score == bestScore)
                {
                    bestMoves.Add(m);
                }
            }

            int diff = GameStats.BotDifficulty;
            if (diff == 0 && moves.Count > 1 && UnityEngine.Random.value < 0.65f)
            {
                // Легкий: часто робить випадковий хід
                return moves[UnityEngine.Random.Range(0, moves.Count)];
            }
            if (diff >= 2 && bestMoves.Count > 1)
            {
                // Тяжко / Дуже тяжко: серед найкращих ходів надає перевагу центру та просуванню вперед
                var preferred = bestMoves[0];
                int bestBonus = int.MinValue;
                foreach (var bm in bestMoves)
                {
                    int bonus = (3 - Mathf.Abs(bm.tx - 3)) + (diff >= 3 ? bm.ty * 2 : bm.ty);
                    if (bonus > bestBonus)
                    {
                        bestBonus = bonus;
                        preferred = bm;
                    }
                }
                return preferred;
            }
            return bestMoves[UnityEngine.Random.Range(0, bestMoves.Count)];
        }

        private List<(int x, int y, bool isCapture, int capX, int capY)> GetMovesForPiece(int x, int y)
        {
            var moves = new List<(int, int, bool, int, int)>();
            var piece = _engine.Board[x, y];
            if (piece.Type == CheckerType.None) return moves;

            int[] dx = { -1, 1, -1, 1 };
            int[] dy = { 1, 1, -1, -1 };

            for (int d = 0; d < 4; d++)
            {
                if (piece.Type == CheckerType.Man)
                {
                    int mx = x + dx[d], my = y + dy[d];
                    int tx = x + 2 * dx[d], ty = y + 2 * dy[d];
                    if (InBounds(tx, ty) &&
                        _engine.Board[mx, my].Type != CheckerType.None &&
                        _engine.Board[mx, my].Color != piece.Color &&
                        _engine.Board[tx, ty].Type == CheckerType.None)
                    {
                        moves.Add((tx, ty, true, mx, my));
                    }
                }
                else
                {
                    int step = 1;
                    bool foundEnemy = false;
                    int ex = -1, ey = -1;
                    while (true)
                    {
                        int nx = x + dx[d] * step;
                        int ny = y + dy[d] * step;
                        if (!InBounds(nx, ny)) break;
                        var p = _engine.Board[nx, ny];
                        if (!foundEnemy)
                        {
                            if (p.Type == CheckerType.None) { step++; continue; }
                            if (p.Color == piece.Color) break;
                            foundEnemy = true; ex = nx; ey = ny;
                        }
                        else
                        {
                            if (p.Type == CheckerType.None) moves.Add((nx, ny, true, ex, ey));
                            else break;
                        }
                        step++;
                    }
                }
            }

            if (moves.Count > 0) return moves;

            if (piece.Type == CheckerType.Man)
            {
                int fwd = piece.Color == CheckerColor.White ? 1 : -1;
                foreach (int side in new[] { -1, 1 })
                {
                    int nx = x + side, ny = y + fwd;
                    if (InBounds(nx, ny) && _engine.Board[nx, ny].Type == CheckerType.None)
                        moves.Add((nx, ny, false, -1, -1));
                }
            }
            else
            {
                for (int d = 0; d < 4; d++)
                {
                    int step = 1;
                    while (true)
                    {
                        int nx = x + dx[d] * step;
                        int ny = y + dy[d] * step;
                        if (!InBounds(nx, ny) || _engine.Board[nx, ny].Type != CheckerType.None) break;
                        moves.Add((nx, ny, false, -1, -1));
                        step++;
                    }
                }
            }
            return moves;
        }

        private void RefreshBoard()
        {
            _turnText.text = _engine.CurrentTurn == CheckerColor.White ? "Хід: БІЛІ" : "Хід: ЧОРНІ";

            for (int y = 0; y < 8; y++)
            {
                for (int x = 0; x < 8; x++)
                {
                    Color baseCol = ((x + y) % 2 == 0) ? _lightColor : _darkColor;
                    if (_selected.HasValue && _selected.Value.x == x && _selected.Value.y == y)
                        baseCol = _selectColor;
                    else
                    {
                        var hint = _legalMoves.Find(m => m.x == x && m.y == y);
                        if (hint != default)
                            baseCol = hint.isCapture ? _captureHintColor : _moveHintColor;
                    }
                    _cellBgs[x, y].color = baseCol;

                    var p = _engine.Board[x, y];
                    var txt = _pieceTexts[x, y];
                    var pImg = _pieceImages[x, y];

                    if (p.Type == CheckerType.None)
                    {
                        txt.text = "";
                        pImg.enabled = false;
                        GameFeedback.SetScale(pImg.transform, false);
                    }
                    else
                    {
                        string colorName = p.Color == CheckerColor.White ? "white" : "black";
                        string typeName = p.Type == CheckerType.King ? "king" : "man";
                        var sp = Resources.Load<Sprite>($"Checkers/{colorName}_{typeName}");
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
                            if (p.Color == CheckerColor.White)
                            {
                                txt.text = p.Type == CheckerType.King ? "◎" : "●";
                                txt.color = new Color(0.98f, 0.96f, 0.90f);
                            }
                            else
                            {
                                txt.text = p.Type == CheckerType.King ? "◉" : "●";
                                txt.color = new Color(0.10f, 0.10f, 0.12f);
                            }
                        }
                    }
                }
            }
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