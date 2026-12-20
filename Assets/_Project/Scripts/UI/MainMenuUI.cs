using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using BoardGames.Network;

namespace BoardGames.UI
{
    public class MainMenuUI : MonoBehaviour
    {
        private GameObject _menuCanvasGo;
        private GameObject _menuPanel;
        private GameObject _modePanel;
        private Text _selectedGameTitle;
        private Text _statusText;
        private GameType _selectedGame;

        private CheckersBoardUI _checkers;
        private ChessBoardUI _chess;
        private DurakTableUI _durak;

        private void Awake()
        {
            BuildCanvasAndUI();
            CacheAndHideBoards();
        }

        private void CacheAndHideBoards()
        {
            _checkers = FindFirstObjectByType<CheckersBoardUI>(FindObjectsInactive.Include);
            _chess = FindFirstObjectByType<ChessBoardUI>(FindObjectsInactive.Include);
            _durak = FindFirstObjectByType<DurakTableUI>(FindObjectsInactive.Include);

            if (_checkers != null) _checkers.gameObject.SetActive(false);
            if (_chess != null) _chess.gameObject.SetActive(false);
            if (_durak != null) _durak.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (_menuCanvasGo != null)
                _menuCanvasGo.SetActive(true);
        }

        private void OnDisable()
        {
            if (_menuCanvasGo != null)
                _menuCanvasGo.SetActive(false);
        }

        private void BuildCanvasAndUI()
        {
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }

            _menuCanvasGo = new GameObject("MainCanvas");
            var canvas = _menuCanvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = _menuCanvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            _menuCanvasGo.AddComponent<GraphicRaycaster>();

            var bg = CreatePanel(_menuCanvasGo.transform, "Background", new Color(0.11f, 0.13f, 0.17f, 1f));
            StretchFull(bg.GetComponent<RectTransform>());

            _menuPanel = CreatePanel(_menuCanvasGo.transform, "MenuPanel", Color.clear);
            StretchFull(_menuPanel.GetComponent<RectTransform>());

            CreateText(_menuPanel.transform, "Title", "ШАХИ • ШАШКИ • ДУРАК", 58, FontStyle.Bold,
                new Vector2(0, 520), new Vector2(960, 140), new Color(0.95f, 0.90f, 0.72f));

            CreateButton(_menuPanel.transform, "BtnChess", "ШАХИ", new Vector2(0, 200),
                new Color(0.20f, 0.45f, 0.35f), () => OpenModeSelection(GameType.Chess, "ШАХИ (FIDE)"));

            CreateButton(_menuPanel.transform, "BtnCheckers", "ШАШКИ", new Vector2(0, 0),
                new Color(0.55f, 0.32f, 0.22f), () => OpenModeSelection(GameType.Checkers, "ШАШКИ (8×8)"));

            CreateButton(_menuPanel.transform, "BtnDurak", "ДУРАК", new Vector2(0, -200),
                new Color(0.22f, 0.35f, 0.58f), () => OpenModeSelection(GameType.Durak, "ДУРАК (36 карт)"));

            _statusText = CreateText(_menuCanvasGo.transform, "StatusText", "Офлайн-режим готовий", 32, FontStyle.Normal,
                new Vector2(0, -685), new Vector2(920, 100), new Color(0.75f, 0.80f, 0.86f));

            _modePanel = CreatePanel(_menuCanvasGo.transform, "ModePanel", Color.clear);
            StretchFull(_modePanel.GetComponent<RectTransform>());

            _selectedGameTitle = CreateText(_modePanel.transform, "SelectedTitle", "", 54, FontStyle.Bold,
                new Vector2(0, 520), new Vector2(960, 120), new Color(0.95f, 0.90f, 0.72f));

            CreateButton(_modePanel.transform, "BtnLocal", "ГРАТИ (НА ОДНОМУ ЕКРАНІ)", new Vector2(0, 180),
                new Color(0.25f, 0.48f, 0.34f), LaunchSelectedGame);

            CreateButton(_modePanel.transform, "BtnAI", "ПРОТИ КОМП'ЮТЕРА (ШІ)", new Vector2(0, 0),
                new Color(0.24f, 0.40f, 0.56f), LaunchSelectedGame);

            CreateButton(_modePanel.transform, "BtnHostBT", "СТВОРИТИ (BLUETOOTH)", new Vector2(0, -180),
                new Color(0.50f, 0.36f, 0.18f), StartBluetoothHost);

            CreateButton(_modePanel.transform, "BtnJoinBT", "ПРИЄДНАТИСЬ (BLUETOOTH)", new Vector2(0, -360),
                new Color(0.42f, 0.28f, 0.52f), StartBluetoothJoin);

            CreateButton(_modePanel.transform, "BtnBack", "НАЗАД", new Vector2(0, -560),
                new Color(0.32f, 0.34f, 0.38f), BackToMainMenu);
            AddStatsAndDifficultyUI(_modePanel.transform);

            _modePanel.SetActive(false);
        }

        private void OpenModeSelection(GameType game, string title)
        {
            _selectedGame = game;
            _selectedGameTitle.text = title;
            _menuPanel.SetActive(false);
            _modePanel.SetActive(true);
            _statusText.text = $"Обрано: {title}";
        }

        private void BackToMainMenu()
        {
            _modePanel.SetActive(false);
            _menuPanel.SetActive(true);
            _statusText.text = "Оберіть гру";
        }

        private void LaunchSelectedGame()
        {
            if (_checkers != null) _checkers.gameObject.SetActive(false);
            if (_chess != null) _chess.gameObject.SetActive(false);
            if (_durak != null) _durak.gameObject.SetActive(false);

            switch (_selectedGame)
            {
                case GameType.Checkers:
                    if (_checkers != null) _checkers.gameObject.SetActive(true);
                    break;
                case GameType.Chess:
                    if (_chess != null) _chess.gameObject.SetActive(true);
                    break;
                case GameType.Durak:
                    if (_durak != null) _durak.gameObject.SetActive(true);
                    break;
            }

            gameObject.SetActive(false);
        }

        private void StartBluetoothHost()
        {
            if (P2PNetworkManager.Instance == null)
            {
                var netGo = new GameObject("P2PNetworkManager");
                netGo.AddComponent<P2PNetworkManager>();
            }
            if (!P2PNetworkManager.Instance.IsBluetoothAvailable)
            {
                _statusText.text = "Bluetooth недоступний на цьому пристрої";
                return;
            }
            P2PNetworkManager.Instance.StartAdvertising("Room_1", _selectedGame);
            _statusText.text = $"Bluetooth: очікування гравця ({_selectedGame})...";
        }

        private void StartBluetoothJoin()
        {
            if (P2PNetworkManager.Instance == null)
            {
                var netGo = new GameObject("P2PNetworkManager");
                netGo.AddComponent<P2PNetworkManager>();
            }
            if (!P2PNetworkManager.Instance.IsBluetoothAvailable)
            {
                _statusText.text = "Bluetooth недоступний на цьому пристрої";
                return;
            }
            P2PNetworkManager.Instance.StartDiscovery();
            _statusText.text = "Bluetooth: пошук кімнат поблизу...";
        }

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

        private void AddStatsAndDifficultyUI(Transform parent)
        {
            string statsLine = $"Перемоги — Шахи: {GameStats.GetWins("Chess")} | Шашки: {GameStats.GetWins("Checkers")} | Дурак: {GameStats.GetWins("Durak")}";
            CreateText(parent, "StatsText", statsLine, 30, FontStyle.Normal,
                new Vector2(0, -755), new Vector2(920, 60), new Color(0.92f, 0.88f, 0.72f));

            var go = new GameObject("DiffBtn");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(0, -860);
            rt.sizeDelta = new Vector2(520, 96);

            var img = go.AddComponent<Image>();
            img.color = new Color(0.28f, 0.36f, 0.48f);

            var btn = go.AddComponent<Button>();
            CreateText(go.transform, "Label", GameStats.DifficultyLabel, 34, FontStyle.Bold,
                Vector2.zero, new Vector2(480, 80), Color.white);

            var diffText = go.GetComponentInChildren<Text>();
            btn.onClick.AddListener(() =>
            {
                GameStats.BotDifficulty = (GameStats.BotDifficulty + 1) % 4;
                diffText.text = GameStats.DifficultyLabel;
                GameFeedback.PlayClick();
            });
        }
        private void CreateButton(Transform parent, string name, string label, Vector2 pos,
            Color bgColor, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(820, 145);

            var img = go.AddComponent<Image>();
            img.color = bgColor;

            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);

            CreateText(go.transform, "Label", label, 40, FontStyle.Bold,
                Vector2.zero, new Vector2(780, 120), Color.white);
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