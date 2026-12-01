// 独立的只读卡池弹窗：固定五列，不复用会触发出牌的 CardView。
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ElementCorridor
{
    public sealed class DeckBagView : MonoBehaviour
    {
        const int Columns = 5;
        static DeckBagView _instance;

        RectTransform _canvasRect, _panel, _content;
        GridLayoutGroup _grid;
        ScrollRect _scroll;
        Vector2 _lastCanvasSize;
        int _cardCount;
        bool _closeRequested;
        GameObject _previousSelection;

        public static bool IsOpen
        {
            get { return _instance != null && _instance.isActiveAndEnabled; }
        }

        public static void Open(IList<CardData> deck, GameDatabase database, Transform canvas)
        {
            if (IsOpen || canvas == null) return;
            var go = new GameObject("DeckBagView", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(canvas, false);
            var view = go.AddComponent<DeckBagView>();
            _instance = view;
            view.Build(deck, database, canvas as RectTransform);
        }

        void Build(IList<CardData> deck, GameDatabase database, RectTransform canvasRect)
        {
            _canvasRect = canvasRect;
            Stretch((RectTransform)transform);
            var blocker = GetComponent<Image>();
            blocker.color = new Color(0.015f, 0.025f, 0.05f, 0.96f);
            blocker.raycastTarget = true;

            _panel = Panel("Panel", transform, new Color(0.055f, 0.075f, 0.125f));
            _panel.anchorMin = _panel.anchorMax = new Vector2(0.5f, 0.5f);
            _panel.anchoredPosition = Vector2.zero;

            var title = TextChild(_panel, "卡池背包", 24);
            SetRect(title.rectTransform, new Vector2(0, 1), Vector2.one, Ui.V(24, -50), Ui.V(-160, -10));
            title.alignment = TextAnchor.MiddleLeft;
            title.color = new Color(0.96f, 0.78f, 0.42f);

            var close = ButtonChild(_panel, "关闭 · Esc");
            SetRect(close.GetComponent<RectTransform>(), Vector2.one, Vector2.one, Ui.V(-142, -54), Ui.V(-20, -14));
            close.onClick.AddListener(RequestClose);

            var counts = new Dictionary<CardData, int>();
            if (deck != null)
            {
                foreach (var card in deck)
                {
                    if (card == null) continue;
                    int count;
                    counts.TryGetValue(card, out count);
                    counts[card] = count + 1;
                }
            }
            var summary = TextChild(_panel, "卡池 " + (deck == null ? 0 : deck.Count) +
                (database == null ? "" : "/" + database.deckCap) + " 张 · 滚轮或拖动浏览", 14);
            SetRect(summary.rectTransform, new Vector2(0, 1), Vector2.one, Ui.V(24, -80), Ui.V(-20, -52));
            summary.alignment = TextAnchor.MiddleLeft;
            summary.color = new Color(0.65f, 0.72f, 0.82f);

            var scrollRoot = Panel("Scroll", _panel, new Color(0.025f, 0.04f, 0.075f));
            SetRect(scrollRoot, Vector2.zero, Vector2.one, Ui.V(18, 18), Ui.V(-18, -90));
            _scroll = scrollRoot.gameObject.AddComponent<ScrollRect>();
            _scroll.horizontal = false;
            _scroll.vertical = true;
            _scroll.movementType = ScrollRect.MovementType.Clamped;
            _scroll.scrollSensitivity = Ui.Px(42);
            _scroll.inertia = true;

            var viewport = Panel("Viewport", scrollRoot, new Color(0.035f, 0.055f, 0.095f));
            Stretch(viewport, Ui.V(2, 2), Ui.V(-20, -2));
            viewport.gameObject.AddComponent<RectMask2D>();
            _content = Panel("Content", viewport, Color.clear);
            _content.GetComponent<Image>().enabled = false;
            _content.anchorMin = new Vector2(0, 1);
            _content.anchorMax = Vector2.one;
            _content.pivot = new Vector2(0.5f, 1);
            _content.anchoredPosition = Vector2.zero;
            _grid = _content.gameObject.AddComponent<GridLayoutGroup>();
            _grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            _grid.constraintCount = Columns;
            _grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            _grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            _grid.childAlignment = TextAnchor.UpperCenter;

            if (deck != null)
            {
                // 逐张展示，重复卡保留原卡池顺序；每张仍标明该卡的总持有数量。
                foreach (var card in deck)
                {
                    if (card == null) continue;
                    AddCard(card, counts[card], database);
                    _cardCount++;
                }
            }
            if (_cardCount == 0)
            {
                var empty = TextChild(viewport, "卡池为空", 20);
                Stretch(empty.rectTransform);
                empty.alignment = TextAnchor.MiddleCenter;
            }

            var scrollbarRoot = Panel("Scrollbar", scrollRoot, new Color(0.08f, 0.11f, 0.17f));
            SetRect(scrollbarRoot, new Vector2(1, 0), Vector2.one, Ui.V(-16, 4), Ui.V(-4, -4));
            var scrollbar = scrollbarRoot.gameObject.AddComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            var sliding = Panel("SlidingArea", scrollbarRoot, Color.clear);
            Stretch(sliding, Ui.V(2, 2), Ui.V(-2, -2));
            sliding.GetComponent<Image>().raycastTarget = false;
            var handle = Panel("Handle", sliding, new Color(0.35f, 0.43f, 0.55f));
            Stretch(handle);
            scrollbar.handleRect = handle;
            scrollbar.targetGraphic = handle.GetComponent<Image>();
            var navigation = scrollbar.navigation;
            navigation.mode = Navigation.Mode.None;
            scrollbar.navigation = navigation;
            _scroll.viewport = viewport;
            _scroll.content = _content;
            _scroll.verticalScrollbar = scrollbar;
            _scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

            if (EventSystem.current != null)
            {
                _previousSelection = EventSystem.current.currentSelectedGameObject;
                EventSystem.current.SetSelectedGameObject(close.gameObject);
            }
            RefreshLayout();
            _scroll.verticalNormalizedPosition = 1;
        }

        void AddCard(CardData card, int quantity, GameDatabase database)
        {
            var root = Panel("card_" + card.cardName, _content, new Color(0.075f, 0.095f, 0.15f));
            var art = Panel("Artwork", root, Color.white);
            SetRect(art, new Vector2(0, 0.35f), Vector2.one, Ui.V(4, 2), Ui.V(-4, -4));
            var image = art.GetComponent<Image>();
            image.sprite = database == null ? null : database.GetFrame(card.element);
            image.preserveAspect = true;
            image.raycastTarget = false;
            if (image.sprite == null) image.color = new Color(0.12f, 0.15f, 0.22f);

            var name = TextChild(root, card.cardName, 15);
            SetRect(name.rectTransform, new Vector2(0, 0.20f), new Vector2(1, 0.35f), Ui.V(6, 0), Ui.V(-6, 0));
            name.fontStyle = FontStyle.Bold;

            var info = TextChild(root, ElementMeta.GetName(card.element) + " · AP " + card.ap + " · 费用 " + card.cost, 13);
            SetRect(info.rectTransform, new Vector2(0, 0.10f), new Vector2(1, 0.20f), Ui.V(4, 0), Ui.V(-4, 0));
            info.color = ElementMeta.GetColor(card.element);

            var quantityText = TextChild(root, "持有 ×" + quantity, 12);
            SetRect(quantityText.rectTransform, Vector2.zero, new Vector2(1, 0.10f), Ui.V(4, 2), Ui.V(-4, 0));
            quantityText.color = new Color(0.96f, 0.78f, 0.42f);
        }

        void RefreshLayout()
        {
            var size = _canvasRect == null ? new Vector2(Screen.width, Screen.height) : _canvasRect.rect.size;
            _lastCanvasSize = size;
            float margin = Mathf.Min(Ui.Px(16), size.x * 0.025f);
            _panel.sizeDelta = new Vector2(Mathf.Min(size.x - margin * 2, Ui.Px(1180)),
                Mathf.Min(size.y - margin * 2, Ui.Px(680)));
            Canvas.ForceUpdateCanvases();
            float gap = Mathf.Min(Ui.Px(12), _scroll.viewport.rect.width * 0.025f);
            int padding = Mathf.RoundToInt(gap);
            float width = Mathf.Max(1, Mathf.Floor((_scroll.viewport.rect.width - padding * 2 - gap * (Columns - 1)) / Columns));
            float height = Mathf.Ceil(width * 1.48f);
            _grid.cellSize = new Vector2(width, height);
            _grid.spacing = new Vector2(gap, gap);
            _grid.padding = new RectOffset(padding, padding, padding, padding);
            int rows = Mathf.CeilToInt(_cardCount / (float)Columns);
            _content.sizeDelta = new Vector2(0, padding * 2 + rows * height + Mathf.Max(0, rows - 1) * gap);
            LayoutRebuilder.ForceRebuildLayoutImmediate(_content);
            _scroll.StopMovement();
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) RequestClose();
        }

        void LateUpdate()
        {
            // 延迟销毁到 LateUpdate，保证所有 GameManager.Update 均能看到 IsOpen，Esc 不会同时开启暂停。
            if (_closeRequested)
            {
                Destroy(gameObject);
                return;
            }
            var size = _canvasRect == null ? new Vector2(Screen.width, Screen.height) : _canvasRect.rect.size;
            if (size != _lastCanvasSize) RefreshLayout();
        }

        void RequestClose()
        {
            _closeRequested = true;
        }

        void OnDestroy()
        {
            if (_instance != this) return;
            _instance = null;
            if (EventSystem.current != null && _previousSelection != null && _previousSelection.activeInHierarchy)
                EventSystem.current.SetSelectedGameObject(_previousSelection);
        }

        static RectTransform Panel(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            return (RectTransform)go.transform;
        }

        static Text TextChild(Transform parent, string value, int size)
        {
            var go = new GameObject("text", typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Ui.TagFont(text, size);
            text.text = value;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 8;
            text.resizeTextMaxSize = Ui.Font(size);
            text.raycastTarget = false;
            return text;
        }

        static Button ButtonChild(Transform parent, string label)
        {
            var root = Panel("button_" + label, parent, new Color(0.16f, 0.22f, 0.32f));
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = root.GetComponent<Image>();
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            root.gameObject.AddComponent<UiInteractionFeedback>();
            var text = TextChild(root, label, 14);
            Stretch(text.rectTransform);
            return button;
        }

        static void Stretch(RectTransform rt, Vector2? min = null, Vector2? max = null)
        {
            SetRect(rt, Vector2.zero, Vector2.one, min ?? Vector2.zero, max ?? Vector2.zero);
        }

        static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 min, Vector2 max)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = min;
            rt.offsetMax = max;
        }
    }
}
