using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using BoardGames.Games.Durak;

namespace BoardGames.UI
{
    public class DurakTableUI : MonoBehaviour
    {
        private DurakHostEngine _engine;
        private Text _infoText;
        private Text _trumpText;
        private Image _trumpIcon;
        private Text _botInfoText;
        private Text _statusText;
        private Transform _tableContainer;
        private Transform _handContainer;
        private GameObject _canvasGo;

        private readonly List<(Card attack, Card? defense)> _tablePairs = new();
        private readonly List<Card> _playerHand = new();
        private readonly List<Card> _botHand = new();

        private bool _isPlayerAttacking = true;
        private bool _botThinking = false;
        private bool _gameOver = false;

        private void Awake()
        {
            _engine = new DurakHostEngine();
            BuildUI();
            StartNewMatch();
        }

        private void OnEnable()
        {
            if (_canvasGo != null) _canvasGo.SetActive(true);
        }

        private void OnDisable()
        {
            _botThinking = false;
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

            _canvasGo = new GameObject("DurakCanvas");
            var canvasGo = _canvasGo;
            var canvas = canvasGo.AddComponent<Canvas>();
            MobilePolish.ApplyTopSafeArea(canvasGo.GetComponent<RectTransform>(), 12f);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 1f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var bg = CreatePanel(canvasGo.transform, "TableBg", Color.white); var bgSp = Resources.Load<Sprite>("Backgrounds/durak_bg"); if (bgSp != null) bg.GetComponent<Image>().sprite = bgSp; else bg.GetComponent<Image>().color = new Color(0.10f, 0.32f, 0.22f, 1f);
            StretchFull(bg.GetComponent<RectTransform>());

            _infoText = CreateText(canvasGo.transform, "InfoText", "ДУРАК • Колода: 24", 42, FontStyle.Bold,
                new Vector2(-150, 820), new Vector2(680, 70), new Color(0.96f, 0.92f, 0.78f));

            _trumpText = CreateText(canvasGo.transform, "TrumpText", "Козир:", 44, FontStyle.Bold,
                new Vector2(260, 820), new Vector2(180, 70), Color.white);

            var trumpIconGo = new GameObject("TrumpIcon");
            trumpIconGo.transform.SetParent(canvasGo.transform, false);
            var tiRt = trumpIconGo.AddComponent<RectTransform>();
            tiRt.anchoredPosition = new Vector2(385, 820);
            tiRt.sizeDelta = new Vector2(64, 64);
            _trumpIcon = trumpIconGo.AddComponent<Image>();
            _trumpIcon.preserveAspect = true;

            _botInfoText = CreateText(canvasGo.transform, "BotInfoText", "Бот: 6 карт", 36, FontStyle.Bold,
                new Vector2(0, 725), new Vector2(960, 60), new Color(0.92f, 0.85f, 0.65f));

            _statusText = CreateText(canvasGo.transform, "StatusText", "Ваш хід — оберіть карту", 32, FontStyle.Normal,
                new Vector2(0, 640), new Vector2(960, 65), new Color(0.85f, 0.92f, 0.88f));

            // Центральний стіл (пари атака/захист)
            var tableGo = CreatePanel(canvasGo.transform, "TableArea", new Color(0.08f, 0.24f, 0.16f, 0.85f));
            var tableRt = tableGo.GetComponent<RectTransform>();
            tableRt.anchoredPosition = new Vector2(0, 180);
            tableRt.sizeDelta = new Vector2(980, 560);

            var tableLayout = tableGo.AddComponent<GridLayoutGroup>();
            tableLayout.cellSize = new Vector2(210, 240);
            tableLayout.spacing = new Vector2(18, 18);
            tableLayout.padding = new RectOffset(20, 20, 20, 20);
            tableLayout.childAlignment = TextAnchor.MiddleCenter;
            _tableContainer = tableGo.transform;

            // Рука гравця
            var handGo = CreatePanel(canvasGo.transform, "HandArea", new Color(0.06f, 0.18f, 0.12f, 0.75f));
            var handRt = handGo.GetComponent<RectTransform>();
            handRt.anchoredPosition = new Vector2(0, -340);
            handRt.sizeDelta = new Vector2(1020, 310);

            var handLayout = handGo.AddComponent<HorizontalLayoutGroup>();
            handLayout.spacing = 10;
            handLayout.padding = new RectOffset(14, 14, 16, 16);
            handLayout.childAlignment = TextAnchor.MiddleCenter;
            handLayout.childForceExpandWidth = false;
            handLayout.childForceExpandHeight = false;
            _handContainer = handGo.transform;

            // Кнопки дій
            CreateActionButton(canvasGo.transform, "BtnBito", "БИТО", new Vector2(-330, -560),
                new Color(0.24f, 0.50f, 0.34f), OnBitoClicked);

            CreateActionButton(canvasGo.transform, "BtnTake", "БЕРУ", new Vector2(0, -560),
                new Color(0.62f, 0.30f, 0.22f), OnTakeClicked);

            CreateActionButton(canvasGo.transform, "BtnNew", "НОВА ГРА", new Vector2(330, -560),
                new Color(0.25f, 0.38f, 0.56f), StartNewMatch);

            CreateActionButton(canvasGo.transform, "BtnBack", "У МЕНЮ", new Vector2(0, -690),
                new Color(0.32f, 0.34f, 0.38f), () =>
                {
                    var menu = FindFirstObjectByType<MainMenuUI>(FindObjectsInactive.Include);
                    if (menu != null)
                    {
                        gameObject.SetActive(false);
                        menu.gameObject.SetActive(true);
                    }
                }, 420);
        }

        private void StartNewMatch()
        {
            StopAllCoroutines();
            _botThinking = false;
            _gameOver = false;
            _engine.StartNewGame(2, DurakMode.Podkidnoy);
            GameFeedback.PlayCapture(true); _tablePairs.Clear();
            _playerHand.Clear();
            _botHand.Clear();

            _playerHand.AddRange(_engine.GetPrivateHandForPlayer(0));
            _botHand.AddRange(_engine.GetPrivateHandForPlayer(1));
            _isPlayerAttacking = true;

            _statusText.text = "Ваш хід! Натисніть на карту для атаки";
            RefreshUI();
        }

        private void OnHandCardClicked(int index)
        {
            if (_botThinking || _gameOver) return;
            if (index < 0 || index >= _playerHand.Count) return;

            var card = _playerHand[index];

            if (_isPlayerAttacking)
            {
                if (_tablePairs.Count > 0 && !CanAddRankToTable(card.Rank))
                {
                    _statusText.text = "Можна підкидати лише карти такого ж рангу!";
                    return;
                }
                if (_tablePairs.Count >= 6 || _botHand.Count == 0) return;

                GameFeedback.PlayCard(); _playerHand.RemoveAt(index);
                _tablePairs.Add((card, null));
                _statusText.text = $"Ви атакуєте: {FormatInline(card)}";
                RefreshUI();

                if (!CheckGameOver())
                    StartCoroutine(BotDefendRoutine());
            }
            else
            {
                // Гравець захищається від невідбитої карти
                int openIdx = _tablePairs.FindIndex(p => !p.defense.HasValue);
                if (openIdx == -1) return;

                var attackCard = _tablePairs[openIdx].attack;
                if (!CanBeat(attackCard, card))
                {
                    _statusText.text = $"Не можна побити {FormatInline(attackCard)} картою {FormatInline(card)}";
                    return;
                }

                GameFeedback.PlayCard(); _playerHand.RemoveAt(index);
                _tablePairs[openIdx] = (attackCard, card);
                _statusText.text = $"Відбито: {FormatInline(card)}";
                RefreshUI();

                if (!CheckGameOver())
                    StartCoroutine(BotFollowUpAttackRoutine());
            }
        }

        private void OnBitoClicked()
        {
            if (_botThinking || _gameOver) return;
            if (_tablePairs.Count == 0) return;

            if (_isPlayerAttacking)
            {
                if (_tablePairs.Exists(p => !p.defense.HasValue))
                {
                    _statusText.text = "Зачекайте, поки бот відіб'ється або візьме";
                    return;
                }
                GameFeedback.PlayCapture(true); _tablePairs.Clear();
                RefillHands(playerFirst: true);
                _isPlayerAttacking = false;
                _statusText.text = "Бито! Хід переходить до бота";
                RefreshUI();

                if (!CheckGameOver())
                    StartCoroutine(BotStartAttackRoutine());
            }
            else
            {
                _statusText.text = "Зараз ви відбиваєтесь (натисніть карту або БЕРУ)";
            }
        }

        private void OnTakeClicked()
        {
            if (_botThinking || _gameOver) return;
            if (_tablePairs.Count == 0) return;

            if (!_isPlayerAttacking)
            {
                foreach (var p in _tablePairs)
                {
                    _playerHand.Add(p.attack);
                    if (p.defense.HasValue) _playerHand.Add(p.defense.Value);
                }
                GameFeedback.PlayCapture(true); _tablePairs.Clear();
                RefillHands(playerFirst: false);
                _statusText.text = "Ви забрали карти. Бот ходить знову";
                RefreshUI();

                if (!CheckGameOver())
                    StartCoroutine(BotStartAttackRoutine());
            }
            else
            {
                _statusText.text = "Зараз ваша атака — натисніть БИТО або підкиньте карту";
            }
        }

        private IEnumerator BotDefendRoutine()
        {
            _botThinking = true;
            _statusText.text = "Бот думає...";
            yield return new WaitForSeconds(0.6f);

            int openIdx = _tablePairs.FindIndex(p => !p.defense.HasValue);
            if (openIdx == -1) { _botThinking = false; yield break; }

            var attackCard = _tablePairs[openIdx].attack;
            int bestIdx = FindBestDefenseIndex(_botHand, attackCard);

            if (bestIdx >= 0)
            {
                var defCard = _botHand[bestIdx];
                _botHand.RemoveAt(bestIdx);
                _tablePairs[openIdx] = (attackCard, defCard);
                _statusText.text = $"Бот відбився: {FormatInline(defCard)}. Підкиньте або БИТО";
            }
            else
            {
                foreach (var p in _tablePairs)
                {
                    _botHand.Add(p.attack);
                    if (p.defense.HasValue) _botHand.Add(p.defense.Value);
                }
                GameFeedback.PlayCapture(true); _tablePairs.Clear();
                RefillHands(playerFirst: true);
                _isPlayerAttacking = true;
                _statusText.text = "Бот забрав карти! Ваш хід знову";
            }

            _botThinking = false;
            RefreshUI();
            CheckGameOver();
        }

        private IEnumerator BotStartAttackRoutine()
        {
            _botThinking = true;
            _statusText.text = "Бот обирає карту для атаки...";
            yield return new WaitForSeconds(0.65f);

            if (_botHand.Count == 0 || _playerHand.Count == 0)
            {
                _botThinking = false;
                CheckGameOver();
                yield break;
            }

            int diff = GameStats.BotDifficulty;
            int bestIdx = FindLowestCardIndex(_botHand);
            if (diff == 0 && _botHand.Count > 1 && UnityEngine.Random.value < 0.45f)
            {
                bestIdx = UnityEngine.Random.Range(0, _botHand.Count);
            }
            else if (diff >= 2 && _botHand.Count > 1)
            {
                int lowestNonTrump = -1;
                for (int i = 0; i < _botHand.Count; i++)
                {
                    if (_botHand[i].Suit == _engine.TrumpSuit) continue;
                    if (lowestNonTrump < 0 || _botHand[i].Rank < _botHand[lowestNonTrump].Rank)
                        lowestNonTrump = i;
                }
                if (lowestNonTrump >= 0) bestIdx = lowestNonTrump;
            }
            var card = _botHand[bestIdx];
            _botHand.RemoveAt(bestIdx);
            _tablePairs.Add((card, null));

            _botThinking = false;
            _statusText.text = $"Бот атакує: {FormatInline(card).Replace(" ()", "").Replace("()", "")}. Відбийтеся або БЕРУ";
            RefreshUI();
            CheckGameOver();
        }

        private IEnumerator BotFollowUpAttackRoutine()
        {
            _botThinking = true;
            yield return new WaitForSeconds(0.6f);

            // Пробуємо підкинути карту такого ж рангу
            int diff = GameStats.BotDifficulty;
            int tossIdx = -1;
            if (_tablePairs.Count < 6 && _playerHand.Count > 0)
            {
                bool skipOnEasy = (diff == 0 && UnityEngine.Random.value < 0.5f);
                if (!skipOnEasy)
                {
                    for (int i = 0; i < _botHand.Count; i++)
                    {
                        var c = _botHand[i];
                        if (!CanAddRankToTable(c.Rank)) continue;
                        bool isTrump = (c.Suit == _engine.TrumpSuit);
                        if (isTrump && !(diff >= 3 && _engine.DeckRemaining <= 4 && (int)c.Rank <= 10)) continue;

                        if (diff >= 2)
                        {
                            if (tossIdx < 0 || c.Rank < _botHand[tossIdx].Rank)
                                tossIdx = i;
                        }
                        else
                        {
                            tossIdx = i;
                            break;
                        }
                    }
                }
            }

            if (tossIdx >= 0)
            {
                var card = _botHand[tossIdx];
                _botHand.RemoveAt(tossIdx);
                _tablePairs.Add((card, null));
                _statusText.text = $"Бот підкидає: {FormatInline(card)}. Відбийтеся або БЕРУ";
            }
            else
            {
                GameFeedback.PlayCapture(true); _tablePairs.Clear();
                RefillHands(playerFirst: false);
                _isPlayerAttacking = true;
                _statusText.text = "Бот каже БИТО! Тепер ваш хід";
            }

            _botThinking = false;
            RefreshUI();
            CheckGameOver();
        }

        private int FindBestDefenseIndex(List<Card> hand, Card attack)
        {
            int bestIdx = -1;
            int bestScore = int.MaxValue;
            for (int i = 0; i < hand.Count; i++)
            {
                if (!CanBeat(attack, hand[i])) continue;
                int score = hand[i].Rank + (hand[i].Suit == _engine.TrumpSuit ? 20 : 0);
                if (score < bestScore)
                {
                    bestScore = score;
                    bestIdx = i;
                }
            }
            return bestIdx;
        }

        private int FindLowestCardIndex(List<Card> hand)
        {
            int bestIdx = 0;
            int bestScore = int.MaxValue;
            for (int i = 0; i < hand.Count; i++)
            {
                int score = hand[i].Rank + (hand[i].Suit == _engine.TrumpSuit ? 20 : 0);
                if (score < bestScore)
                {
                    bestScore = score;
                    bestIdx = i;
                }
            }
            return bestIdx;
        }

        private bool CanBeat(Card attack, Card defense)
        {
            if (defense.Suit == attack.Suit && defense.Rank > attack.Rank) return true;
            if (defense.Suit == _engine.TrumpSuit && attack.Suit != _engine.TrumpSuit) return true;
            return false;
        }

        private bool CanAddRankToTable(int rank)
        {
            foreach (var p in _tablePairs)
            {
                if (p.attack.Rank == rank) return true;
                if (p.defense.HasValue && p.defense.Value.Rank == rank) return true;
            }
            return false;
        }

        private void RefillHands(bool playerFirst)
        {
            // Для простого прототипу добір карт виконується напряму з двигуна, якщо в ньому залишилась колода
            if (_engine.DeckRemaining <= 0) return;

            var first = playerFirst ? _playerHand : _botHand;
            var second = playerFirst ? _botHand : _playerHand;
            int firstId = playerFirst ? 0 : 1;
            int secondId = playerFirst ? 1 : 0;

            // _engine.RefillHands(); // Метод відсутній у DurakHostEngine
            first.Clear();
            first.AddRange(_engine.GetPrivateHandForPlayer(firstId));
            second.Clear();
            second.AddRange(_engine.GetPrivateHandForPlayer(secondId));
        }

        private bool CheckGameOver()
        {
            if (_engine.DeckRemaining > 0) return false;
            if (_playerHand.Count == 0 && _botHand.Count == 0)
            {
                _statusText.text = "НІЧИЯ! Натисніть НОВА ГРА";
                _gameOver = true;
                return true;
            }
            if (_playerHand.Count == 0)
            {
                GameFeedback.PlayWin(); _statusText.text = "ПЕРЕМОГА! Ви вийшли першим";
                _gameOver = true;
                return true;
            }
            if (_botHand.Count == 0)
            {
                _statusText.text = "ПОРАЗКА! Бот переміг";
                _gameOver = true;
                return true;
            }
            return false;
        }

        private void RefreshUI()
        {
            _infoText.text = $"ДУРАК • Колода: {_engine.DeckRemaining}";
            var trumpSprite = Resources.Load<Sprite>($"Suits/{_engine.TrumpSuit.ToString().ToLower()}");
            if (trumpSprite != null && _trumpIcon != null)
            {
                _trumpText.text = "Козир:";
                _trumpText.color = Color.white;
                _trumpIcon.sprite = trumpSprite;
                _trumpIcon.enabled = true;
            }
            else
            {
                _trumpText.text = $"Козир: {GetSuitSymbol(_engine.TrumpSuit)}";
                _trumpText.color = IsRed(_engine.TrumpSuit) ? new Color(1f, 0.42f, 0.42f) : Color.white;
                if (_trumpIcon != null) _trumpIcon.enabled = false;
            }
            _botInfoText.text = $"Бот: {_botHand.Count} карт";

            foreach (Transform child in _tableContainer) Destroy(child.gameObject);
            foreach (Transform child in _handContainer) Destroy(child.gameObject);

            foreach (var pair in _tablePairs)
                CreateTablePairView(_tableContainer, pair.attack, pair.defense);

            for (int i = 0; i < _playerHand.Count; i++)
            {
                int idx = i;
                CreateCardView(_handContainer, _playerHand[i], () => OnHandCardClicked(idx));
            }
        }

        private void CreateTablePairView(Transform parent, Card attack, Card? defense)
        {
            var slot = new GameObject("Pair");
            slot.transform.SetParent(parent, false);
            slot.AddComponent<RectTransform>().sizeDelta = new Vector2(210, 240);

            var atkGo = CreateSingleCardObject(slot.transform, attack, null, new Vector2(-22, 12));
            if (defense.HasValue)
                CreateSingleCardObject(slot.transform, defense.Value, null, new Vector2(22, -12));
        }

        private void CreateCardView(Transform parent, Card card, UnityEngine.Events.UnityAction onClick)
        {
            CreateSingleCardObject(parent, card, onClick, Vector2.zero);
        }

                private GameObject CreateSingleCardObject(Transform parent, Card card, UnityEngine.Events.UnityAction onClick, Vector2 pos)
        {
            var go = new GameObject($"Card_{card.Suit}_{card.Rank}");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(138, 205);

            var le = go.AddComponent<LayoutElement>();
            le.preferredWidth = 138;
            le.preferredHeight = 205;
            le.minWidth = 120;
            le.minHeight = 180;

            // Зовнішня рамка + фон карти
            var borderImg = go.AddComponent<Image>();
            borderImg.color = new Color(0.18f, 0.20f, 0.22f, 1f);

            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
            shadow.effectDistance = new Vector2(4, -5);

            if (onClick != null)
            {
                var btn = go.AddComponent<Button>();
                btn.onClick.AddListener(onClick);
            }

            // Внутрішня біла площина карти (відступ 3px утворює тонку рамку)
            var faceGo = new GameObject("Face");
            faceGo.transform.SetParent(go.transform, false);
            var faceRt = faceGo.AddComponent<RectTransform>();
            faceRt.anchorMin = Vector2.zero;
            faceRt.anchorMax = Vector2.one;
            faceRt.offsetMin = new Vector2(3, 3);
            faceRt.offsetMax = new Vector2(-3, -3);
            var faceImg = faceGo.AddComponent<Image>();
            faceImg.color = new Color(0.98f, 0.97f, 0.94f, 1f);
            faceImg.raycastTarget = false;

            Color suitColor = IsRed(card.Suit) ? new Color(0.80f, 0.14f, 0.14f) : new Color(0.10f, 0.10f, 0.12f);
            string rankStr = card.Rank switch { 11 => "J", 12 => "Q", 13 => "K", 14 => "A", _ => card.Rank.ToString() };
            var suitSprite = Resources.Load<Sprite>($"Suits/{card.Suit.ToString().ToLower()}");

            // Декоративна внутрішня рамка для фігурних карт (J, Q, K, A)
            if (card.Rank >= 11)
            {
                var innerBorderGo = new GameObject("InnerFrame");
                innerBorderGo.transform.SetParent(faceGo.transform, false);
                var ibRt = innerBorderGo.AddComponent<RectTransform>();
                ibRt.anchorMin = Vector2.zero;
                ibRt.anchorMax = Vector2.one;
                ibRt.offsetMin = new Vector2(18, 22);
                ibRt.offsetMax = new Vector2(-18, -22);
                var ibImg = innerBorderGo.AddComponent<Image>();
                ibImg.color = new Color(suitColor.r, suitColor.g, suitColor.b, 0.08f);
                ibImg.raycastTarget = false;

                var ibOutline = innerBorderGo.AddComponent<Outline>();
                ibOutline.effectColor = new Color(suitColor.r, suitColor.g, suitColor.b, 0.35f);
                ibOutline.effectDistance = new Vector2(1.5f, -1.5f);
            }

            // ===== Верхній лівий кутовий індекс =====
            var tlRank = CreateText(faceGo.transform, "TL_Rank", rankStr, 26, FontStyle.Bold,
                new Vector2(-46, 76), new Vector2(36, 30), suitColor);
            tlRank.raycastTarget = false;

            if (suitSprite != null)
            {
                var tlIcon = new GameObject("TL_Suit");
                tlIcon.transform.SetParent(faceGo.transform, false);
                var tlRt = tlIcon.AddComponent<RectTransform>();
                tlRt.anchoredPosition = new Vector2(-46, 52);
                tlRt.sizeDelta = new Vector2(22, 22);
                var tlImg = tlIcon.AddComponent<Image>();
                tlImg.sprite = suitSprite;
                tlImg.preserveAspect = true;
                tlImg.raycastTarget = false;
            }

            // ===== Нижній правий кутовий індекс (перевернутий на 180°) =====
            var brRank = CreateText(faceGo.transform, "BR_Rank", rankStr, 26, FontStyle.Bold,
                new Vector2(46, -76), new Vector2(36, 30), suitColor);
            brRank.rectTransform.localEulerAngles = new Vector3(0, 0, 180);
            brRank.raycastTarget = false;

            if (suitSprite != null)
            {
                var brIcon = new GameObject("BR_Suit");
                brIcon.transform.SetParent(faceGo.transform, false);
                var brRt = brIcon.AddComponent<RectTransform>();
                brRt.anchoredPosition = new Vector2(46, -52);
                brRt.sizeDelta = new Vector2(22, 22);
                brRt.localEulerAngles = new Vector3(0, 0, 180);
                var brImg = brIcon.AddComponent<Image>();
                brImg.sprite = suitSprite;
                brImg.preserveAspect = true;
                brImg.raycastTarget = false;
            }

            // ===== Центр карти =====
            if (suitSprite != null)
            {
                var centerIcon = new GameObject("CenterSuit");
                centerIcon.transform.SetParent(faceGo.transform, false);
                var cRt = centerIcon.AddComponent<RectTransform>();
                cRt.anchoredPosition = card.Rank >= 11 ? new Vector2(0, -10) : Vector2.zero;
                cRt.sizeDelta = card.Rank >= 11 ? new Vector2(62, 62) : new Vector2(72, 72);
                var cImg = centerIcon.AddComponent<Image>();
                cImg.sprite = suitSprite;
                cImg.preserveAspect = true;
                cImg.raycastTarget = false;

                if (card.Rank >= 11)
                {
                    var centerRank = CreateText(faceGo.transform, "CenterRank", rankStr, 36, FontStyle.Bold,
                        new Vector2(0, 34), new Vector2(60, 44), suitColor);
                    centerRank.raycastTarget = false;
                }
            }
            else
            {
                var fallback = CreateText(faceGo.transform, "CenterFallback", FormatCard(card), 38, FontStyle.Bold,
                    Vector2.zero, new Vector2(100, 100), suitColor);
                fallback.raycastTarget = false;
            }

            return go;
        }

        private string FormatCard(Card c)
        {
            string r = c.Rank switch { 11 => "J", 12 => "Q", 13 => "K", 14 => "A", _ => c.Rank.ToString() };
            return $"{r}\n{GetSuitSymbol(c.Suit)}";
        }

        private string FormatInline(Card c)
        {
            string r = c.Rank switch { 11 => "J", 12 => "Q", 13 => "K", 14 => "A", _ => c.Rank.ToString() };
            return $"{r}{GetSuitSymbol(c.Suit)}";
        }

        private string GetSuitSymbol(Suit s) => s switch
        {
            Suit.Hearts => "Ч (♥)",
            Suit.Diamonds => "Б (♦)",
            Suit.Clubs => "Х (♣)",
            Suit.Spades => "П (♠)",
            _ => "?"
        };

        private bool IsRed(Suit s) => s == Suit.Hearts || s == Suit.Diamonds;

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

        private void CreateActionButton(Transform parent, string name, string label, Vector2 pos,
            Color bgColor, UnityEngine.Events.UnityAction onClick, float width = 290)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(width, 100);
            var img = go.AddComponent<Image>();
            img.color = bgColor;
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);
            CreateText(go.transform, "Label", label, 32, FontStyle.Bold,
                Vector2.zero, new Vector2(width - 20, 88), Color.white);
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