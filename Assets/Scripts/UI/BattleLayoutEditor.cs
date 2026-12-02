using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ElementCorridor
{
    /// <summary>A separate sample battle; only Save writes the active layout.</summary>
    [DisallowMultipleComponent]
    public sealed class BattleLayoutEditor : MonoBehaviour
    {
        public RectTransform PreviewRoot { get; private set; }
        public UILayoutPresetData Draft { get; private set; }

        UIManager _ui;
        GameDatabase _database;
        Action _onSaved, _onClosed;
        RectTransform _previewArea, _visuals, _playerArea, _enemyArea, _handArea;
        PlayerView _player;
        HandFanLayout _fan;
        Text _status;
        readonly List<EnemyView> _enemies = new List<EnemyView>();
        readonly List<CardView> _cards = new List<CardView>();
        readonly List<UnityEngine.Object> _samples = new List<UnityEngine.Object>();
        readonly List<UILayoutDragHandle> _handles = new List<UILayoutDragHandle>();
        readonly List<RectTransform> _targets = new List<RectTransform>();
        readonly List<Selectable> _backgroundControls = new List<Selectable>();
        readonly List<Navigation> _backgroundNavigation = new List<Navigation>();
        readonly Vector3[] _corners = new Vector3[4];
        GameObject _previousSelection;
        Vector2 _sourceSize;
        float _fontScale, _playerScale, _enemyScale;
        bool _initialized, _finished;

        public static BattleLayoutEditor Open(UIManager ui, GameDatabase database, Action onSaved, Action onClosed)
        {
            if (ui == null) throw new ArgumentNullException(nameof(ui));
            Transform parent = ui.shakeRoot != null ? ui.shakeRoot : ui.canvas != null ? ui.canvas.transform : null;
            if (parent == null) throw new InvalidOperationException("Build UIManager before opening the layout editor.");
            var existing = parent.GetComponentInChildren<BattleLayoutEditor>(true);
            if (existing != null && !existing._finished) return existing;
            var go = new GameObject("BattleLayoutEditor", typeof(RectTransform), typeof(Image), typeof(BattleLayoutEditor));
            go.transform.SetParent(parent, false);
            var editor = go.GetComponent<BattleLayoutEditor>();
            editor._ui = ui;
            editor._database = database;
            editor._onSaved = onSaved;
            editor._onClosed = onClosed;
            editor.Draft = UILayoutSettings.Copy(UILayoutSettings.Active);
            UILayoutSettings.Clamp(editor.Draft);
            editor._initialized = true;
            try { editor.Build(); }
            catch { editor.Cancel(); throw; }
            return editor;
        }

        public void Move(int slot, Vector2 normalizedDelta)
        {
            if (_finished || Draft == null || !Finite(normalizedDelta.x) || !Finite(normalizedDelta.y)) return;
            if (slot == 0) Draft.player += normalizedDelta;
            else if (slot == 1) Draft.enemies += normalizedDelta;
            else if (slot == 2) Draft.hand += normalizedDelta;
            else return;
            UILayoutSettings.Clamp(Draft);
            ApplyDraft();
        }

        public void ResetDraft()
        {
            if (_finished || Draft == null) return;
            var defaults = new UILayoutPresetData();
            Draft.player = defaults.player;
            Draft.enemies = defaults.enemies;
            Draft.hand = defaults.hand;
            UILayoutSettings.Clamp(Draft);
            ApplyDraft();
        }

        public void Save()
        {
            if (_finished || Draft == null) return;
            UILayoutSettings.Clamp(Draft);
            UILayoutSettings.SaveCurrent(Draft.name, Draft.player, Draft.enemies, Draft.hand);
            Finish(true);
        }

        public void Cancel() { Finish(false); }

        void Build()
        {
            var root = (RectTransform)transform;
            Stretch(root);
            transform.SetAsLastSibling();
            GetComponent<Image>().color = new Color(0.018f, 0.027f, 0.047f, 1f);
            GetComponent<Image>().raycastTarget = true;
            CaptureNavigation();

            var top = Panel("Toolbar", root, new Color(0.055f, 0.08f, 0.12f, 1f));
            SetRect(top, new Vector2(0, 1), Vector2.one, Ui.V(0, -96), Vector2.zero);
            var title = Label("Title", top, "战斗布局编辑", 25, TextAnchor.MiddleLeft);
            SetRect(title.rectTransform, Vector2.zero, Vector2.one, Ui.V(24, 42), Ui.V(-24, -5));
            title.color = new Color(0.96f, 0.78f, 0.42f);
            var help = Label("Instructions", top, "按住主角、任一敌人或手牌的彩色框拖动 · 敌人整体移动 · 保存后生效 · Esc 取消", 14, TextAnchor.MiddleLeft);
            SetRect(help.rectTransform, Vector2.zero, Vector2.one, Ui.V(24, 7), Ui.V(-24, -50));

            _previewArea = Panel("PreviewArea", root, new Color(0.009f, 0.016f, 0.03f, 1f));
            SetRect(_previewArea, Vector2.zero, Vector2.one, Ui.V(22, 106), Ui.V(-22, -108));
            _previewArea.GetComponent<Image>().raycastTarget = false;
            _previewArea.gameObject.AddComponent<RectMask2D>();
            PreviewRoot = Rect("SampleBattleViewport", _previewArea);
            PreviewRoot.anchorMin = PreviewRoot.anchorMax = PreviewRoot.pivot = new Vector2(0.5f, 0.5f);
            PreviewRoot.anchoredPosition = Vector2.zero;
            _visuals = Rect("NonInteractiveBattleVisuals", PreviewRoot);
            Stretch(_visuals);
            var group = _visuals.gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;
            var environment = new GameObject("BattleEnvironment", typeof(RectTransform), typeof(BattleEnvironment));
            environment.transform.SetParent(_visuals, false);
            var landscape = environment.GetComponent<BattleEnvironment>();
            Stretch(landscape.rectTransform);
            landscape.SetWorld(_database != null ? _database.GetWorld(0) : null, false);
            var world = Label("SampleWorld", _visuals, "示例战场 · 独立预览", 16, TextAnchor.MiddleLeft);
            SetRect(world.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Ui.V(20, -62), Ui.V(620, -10));
            world.color = new Color(0.96f, 0.78f, 0.42f);
            _playerArea = Rect("PlayerAnchor", _visuals);
            _enemyArea = Rect("Enemies", _visuals);
            _handArea = Rect("Hand", _visuals);
            BuildSamples();
            AddHandle(0, (RectTransform)_player.transform, "主角 · 拖动", new Color(0.35f, 0.86f, 0.94f));
            foreach (var enemy in _enemies)
                AddHandle(1, (RectTransform)enemy.transform, "敌人区域 · 拖动", new Color(1f, 0.61f, 0.35f));
            AddHandle(2, null, "手牌区域 · 拖动", new Color(0.64f, 0.86f, 0.43f));

            var bottom = Panel("Actions", root, new Color(0.055f, 0.08f, 0.12f, 1f));
            SetRect(bottom, Vector2.zero, new Vector2(1, 0), Vector2.zero, Ui.V(0, 96));
            _status = Label("DraftStatus", bottom, "", 13, TextAnchor.MiddleCenter);
            SetRect(_status.rectTransform, new Vector2(0, 1), Vector2.one, Ui.V(12, -33), Ui.V(-12, -3));
            var reset = Button("恢复默认位置", bottom, false, ResetDraft);
            var cancel = Button("取消", bottom, false, Cancel);
            var save = Button("保存布局", bottom, true, Save);
            SetRect((RectTransform)reset.transform, new Vector2(0, 0), new Vector2(0.32f, 0), Ui.V(22, 10), Ui.V(-7, 56));
            SetRect((RectTransform)cancel.transform, new Vector2(0.34f, 0), new Vector2(0.65f, 0), Ui.V(0, 10), Ui.V(0, 56));
            SetRect((RectTransform)save.transform, new Vector2(0.67f, 0), new Vector2(1, 0), Ui.V(7, 10), Ui.V(-22, 56));
            SetNavigation(reset, save, cancel);
            SetNavigation(cancel, reset, save);
            SetNavigation(save, cancel, reset);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(cancel.gameObject);
            RefreshSettings();
            FitPreview();
        }

        void BuildSamples()
        {
            _player = Rect("SamplePlayer", _playerArea).gameObject.AddComponent<PlayerView>();
            int hp = _database != null ? Mathf.Max(1, _database.maxHp) : 110;
            int ap = _database != null ? Mathf.Max(1, _database.apPerTurn) : 3;
            _player.Init(new PlayerState { hp = hp, maxHp = hp, ap = ap, maxAp = ap, shield = 8 });
            var prt = (RectTransform)_player.transform;
            prt.anchorMin = prt.anchorMax = prt.pivot = new Vector2(0.5f, 0f);
            prt.anchoredPosition = Vector2.zero;
            for (int i = 0; i < 3; i++)
            {
                EnemyData source = _database != null && _database.allEnemies != null && i < _database.allEnemies.Count ? _database.allEnemies[i] : null;
                var data = source != null ? Instantiate(source) : ScriptableObject.CreateInstance<EnemyData>();
                data.hideFlags = HideFlags.DontSave;
                if (string.IsNullOrEmpty(data.enemyName)) data.enemyName = i == 1 ? "回廊守卫" : "余烬侍从";
                if (source == null) { data.faction = EnemyFaction.Fire; data.role = i == 1 ? EnemyRole.Elite : EnemyRole.Minion; }
                _samples.Add(data);
                int enemyHp = Mathf.Max(1, data.hp);
                var state = new EnemyState
                {
                    name = data.enemyName, faction = data.faction, role = data.role, source = data,
                    hp = enemyHp, maxHp = enemyHp, atk = data.attack, baseAtk = data.attack,
                    def = data.defense, baseDef = data.defense, armor = data.armor,
                    intent = data.intent, elite = data.role == EnemyRole.Elite, isBoss = data.role == EnemyRole.Boss
                };
                var view = Rect("SampleEnemy" + i, _enemyArea).gameObject.AddComponent<EnemyView>();
                view.Init(null, state, data);
                _enemies.Add(view);
            }
            _fan = _handArea.gameObject.AddComponent<HandFanLayout>();
            for (int i = 0; i < 5; i++)
            {
                CardData source = null;
                if (_database != null && _database.startDeck != null && _database.startDeck.Count > 0)
                    source = _database.startDeck[i % _database.startDeck.Count];
                if (source == null && _database != null && _database.allCards != null && _database.allCards.Count > 0)
                    source = _database.allCards[i % _database.allCards.Count];
                var data = source != null ? Instantiate(source) : ScriptableObject.CreateInstance<CardData>();
                data.hideFlags = HideFlags.DontSave;
                if (source == null)
                {
                    data.cardName = new[] { "火花", "冰霜", "毒刺", "雷鸣", "微风" }[i];
                    data.element = (ElementType)(i + 1);
                    data.ap = 1;
                    data.desc = "示例卡牌 · 用于预览手牌布局";
                }
                _samples.Add(data);
                var view = Rect("SampleCard" + i, _handArea).gameObject.AddComponent<CardView>();
                view.Init(null, data, false, false);
                var cardGroup = view.GetComponent<CanvasGroup>();
                cardGroup.alpha = 1f;
                cardGroup.interactable = false;
                cardGroup.blocksRaycasts = false;
                var art = view.transform.Find("art");
                if (art != null && _database != null)
                {
                    var image = art.GetComponent<Image>();
                    image.sprite = _database.GetFrame(data.element);
                    if (image.sprite != null) image.color = Color.white;
                }
                _cards.Add(view);
            }
            // Even nested Graphics with their own groups cannot run battle handlers.
            foreach (var graphic in _visuals.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;
        }

        void AddHandle(int slot, RectTransform target, string label, Color color)
        {
            var rect = Panel("Drag_" + slot + "_" + _handles.Count, PreviewRoot, Color.clear);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            float thickness = Mathf.Max(1f, Ui.Px(2));
            Border(rect, "Left", color, Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(thickness, 0));
            Border(rect, "Right", color, new Vector2(1, 0), Vector2.one, new Vector2(-thickness, 0), Vector2.zero);
            Border(rect, "Bottom", color, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, thickness));
            Border(rect, "Top", color, new Vector2(0, 1), Vector2.one, new Vector2(0, -thickness), Vector2.zero);
            var handle = rect.gameObject.AddComponent<UILayoutDragHandle>();
            handle.Init(this, slot, color);
            var tab = Panel("LabelBackground", rect, new Color(0.025f, 0.04f, 0.065f, 0.94f));
            tab.GetComponent<Image>().raycastTarget = false;
            SetRect(tab, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -Ui.Px(23)), Vector2.zero);
            var text = Label("Label", tab, label, 12, TextAnchor.MiddleCenter);
            text.color = color;
            Stretch(text.rectTransform);
            _handles.Add(handle);
            _targets.Add(target);
        }

        void ApplyDraft()
        {
            if (PreviewRoot == null) return;
            BattleLayoutGeometry.Apply(_playerArea, _enemyArea, _handArea, Draft);
            BattleLayoutGeometry.PlaceEnemies(_enemyArea, _enemies);
            _fan.SetCards(_cards, null);
            foreach (var card in _cards) card.transform.localScale = Vector3.one * Draft.handScale;
            UpdateHandles();
            if (_status != null)
                _status.text = "草稿 · " + Draft.name + "    主角 " + Position(Draft.player) + "    敌人 " + Position(Draft.enemies) + "    手牌 " + Position(Draft.hand);
        }

        void FitPreview()
        {
            var battle = _ui != null && _ui.battleScreen != null ? _ui.battleScreen.transform as RectTransform : null;
            Vector2 size = battle != null ? battle.rect.size : Vector2.zero;
            if (size.x <= 0f || size.y <= 0f)
            {
                var parent = transform.parent as RectTransform;
                size = parent != null ? parent.rect.size : new Vector2(Screen.width, Screen.height);
                size.y -= Ui.Px(56);
            }
            size = new Vector2(Mathf.Max(1, size.x), Mathf.Max(1, size.y));
            bool changed = size != _sourceSize;
            _sourceSize = size;
            PreviewRoot.sizeDelta = size;
            float scale = Mathf.Min(_previewArea.rect.width / size.x, _previewArea.rect.height / size.y);
            PreviewRoot.localScale = Vector3.one * Mathf.Max(0.001f, scale);
            if (changed) ApplyDraft();
        }

        void UpdateHandles()
        {
            for (int i = 0; i < _handles.Count; i++)
            {
                Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
                Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
                if (_targets[i] != null) Encapsulate(_targets[i], ref min, ref max);
                else foreach (var card in _cards) Encapsulate((RectTransform)card.transform, ref min, ref max);
                if (!Finite(min.x)) continue;
                float padding = Ui.Px(5);
                min -= Vector2.one * padding;
                max += Vector2.one * padding;
                var rect = (RectTransform)_handles[i].transform;
                rect.anchoredPosition = (min + max) * 0.5f;
                rect.sizeDelta = max - min;
            }
        }

        void Encapsulate(RectTransform rect, ref Vector2 min, ref Vector2 max)
        {
            rect.GetWorldCorners(_corners);
            for (int i = 0; i < 4; i++)
            {
                Vector2 point = PreviewRoot.InverseTransformPoint(_corners[i]);
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }
        }

        void RefreshSettings()
        {
            _fontScale = Ui.FontScale;
            _playerScale = Ui.PlayerScale;
            _enemyScale = Ui.EnemyScale;
            Ui.ApplyFontScale(transform);
            _player.ApplyScale(_playerScale);
            foreach (var enemy in _enemies) enemy.ApplyScale(_enemyScale);
        }

        void Update()
        {
            if (!_initialized || _finished) return;
            if (Input.GetKeyDown(KeyCode.Escape)) { Cancel(); return; }
            if (_fontScale != Ui.FontScale || _playerScale != Ui.PlayerScale || _enemyScale != Ui.EnemyScale) RefreshSettings();
        }

        void LateUpdate()
        {
            if (!_initialized || _finished || PreviewRoot == null) return;
            FitPreview();
            UpdateHandles();
        }

        void CaptureNavigation()
        {
            if (EventSystem.current != null) _previousSelection = EventSystem.current.currentSelectedGameObject;
            if (_ui.canvas == null) return;
            foreach (var control in _ui.canvas.GetComponentsInChildren<Selectable>(true))
            {
                _backgroundControls.Add(control);
                _backgroundNavigation.Add(control.navigation);
                var navigation = control.navigation;
                navigation.mode = Navigation.Mode.None;
                control.navigation = navigation;
            }
        }

        void Finish(bool saved, bool destroy = true)
        {
            if (_finished) return;
            _finished = true;
            for (int i = 0; i < _backgroundControls.Count; i++)
                if (_backgroundControls[i] != null) _backgroundControls[i].navigation = _backgroundNavigation[i];
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(_previousSelection != null && _previousSelection.activeInHierarchy ? _previousSelection : null);
            if (destroy) { gameObject.SetActive(false); Destroy(gameObject); }
            var onSaved = _onSaved;
            var onClosed = _onClosed;
            _onSaved = _onClosed = null;
            try { if (saved) onSaved?.Invoke(); }
            finally { onClosed?.Invoke(); }
        }

        void OnDisable() { if (_initialized && !_finished) Finish(false); }
        void OnDestroy()
        {
            try { if (_initialized && !_finished) Finish(false, false); }
            finally { foreach (var sample in _samples) if (sample != null) Destroy(sample); }
        }

        static bool Finite(float value) { return !float.IsNaN(value) && !float.IsInfinity(value); }
        static string Position(Vector2 value) { return value.x.ToString("0.00") + ", " + value.y.ToString("0.00"); }
        static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }
        static RectTransform Panel(string name, Transform parent, Color color)
        {
            var rect = Rect(name, parent);
            rect.gameObject.AddComponent<Image>().color = color;
            return rect;
        }
        static void Border(RectTransform parent, string name, Color color, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            var line = Panel(name, parent, new Color(color.r, color.g, color.b, 0.9f));
            line.GetComponent<Image>().raycastTarget = false;
            SetRect(line, min, max, offsetMin, offsetMax);
        }
        static Text Label(string name, Transform parent, string value, int size, TextAnchor alignment)
        {
            var text = Rect(name, parent).gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Ui.TagFont(text, size);
            text.text = value;
            text.alignment = alignment;
            text.color = new Color(0.82f, 0.88f, 0.95f);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            return text;
        }
        static Button Button(string title, Transform parent, bool primary, Action action)
        {
            var rect = Panel(title, parent, primary ? new Color(0.92f, 0.71f, 0.34f) : new Color(0.12f, 0.17f, 0.25f));
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            button.onClick.AddListener(() => action());
            var label = Label("Label", rect, title, 16, TextAnchor.MiddleCenter);
            if (primary) label.color = new Color(0.06f, 0.08f, 0.12f);
            Stretch(label.rectTransform);
            return button;
        }
        static void SetNavigation(Selectable control, Selectable left, Selectable right)
        {
            control.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = left, selectOnRight = right };
        }
        static void Stretch(RectTransform rect) { SetRect(rect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); }
        static void SetRect(RectTransform rect, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = min; rect.anchorMax = max;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = offsetMin; rect.offsetMax = offsetMax;
        }
    }
}
