#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ElementCorridor.Editor
{
    public static class BattleSettingsValidation
    {
        const string Key = "ElementCorridor.BattleSettingsValidation";
        public const string Output = "F:/Unity/Temp/battle-settings-validation";
        public static void Run()
        {
            Directory.CreateDirectory(Output);
            if (File.Exists(Output + "/passed.txt")) File.Delete(Output + "/passed.txt");
            SessionState.SetBool(Key, true);
            EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
            EditorApplication.EnterPlaymode();
        }
        [InitializeOnLoadMethod]
        static void Hook()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (!SessionState.GetBool(Key, false)) return;
                if (state == PlayModeStateChange.EnteredPlayMode)
                    new GameObject("BattleSettingsValidation").AddComponent<BattleSettingsValidationDriver>();
                if (state == PlayModeStateChange.EnteredEditMode)
                {
                    SessionState.SetBool(Key, false);
                    EditorApplication.Exit(File.Exists(Output + "/passed.txt") ? 0 : 1);
                }
            };
        }
    }

    public class BattleSettingsValidationDriver : MonoBehaviour
    {
        readonly List<string> _checks = new List<string>();
        string _error;
        UILayoutPresetData _original;
        string _layoutJson;
        bool _hadLayoutJson;
        int _originalIndex;
        bool _hadIndex;
        int _resolution;
        bool _fullscreen;
        IEnumerator Start()
        {
            Application.logMessageReceived += LogError;
            yield return null;
            yield return null;
            _original = UILayoutSettings.Copy(UILayoutSettings.Active);
            _hadLayoutJson = PlayerPrefs.HasKey("settings.ui.layout.presets");
            _layoutJson = PlayerPrefs.GetString("settings.ui.layout.presets", "");
            _hadIndex = PlayerPrefs.HasKey("settings.ui.layout.active");
            _originalIndex = UILayoutSettings.ActiveIndex;
            _resolution = SettingsManager.ResolutionIndex;
            _fullscreen = SettingsManager.Fullscreen;
            IEnumerator suite = Suite();
            while (true)
            {
                bool next = false;
                try { next = suite.MoveNext(); }
                catch (Exception ex) { _error = ex.ToString(); Debug.LogException(ex); }
                if (!next) break;
                yield return suite.Current;
            }
            try
            {
                SettingsManager.SetResolutionIndex(_resolution);
                SettingsManager.SetFullscreen(_fullscreen);
                if (_hadLayoutJson) PlayerPrefs.SetString("settings.ui.layout.presets", _layoutJson);
                else PlayerPrefs.DeleteKey("settings.ui.layout.presets");
                if (_hadIndex) PlayerPrefs.SetInt("settings.ui.layout.active", _originalIndex);
                else PlayerPrefs.DeleteKey("settings.ui.layout.active");
                PlayerPrefs.Save();
                typeof(UILayoutSettings).GetField("_items", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, null);
            }
            catch (Exception ex) { _error = ex.ToString(); }
            Application.logMessageReceived -= LogError;
            File.WriteAllText(BattleSettingsValidation.Output + "/report.txt", string.Join("\n", _checks) + "\n" + (_error ?? "PASS"));
            if (_error == null)
            {
                File.WriteAllText(BattleSettingsValidation.Output + "/passed.txt", string.Join("\n", _checks));
                Debug.Log("[BATTLE-SETTINGS] PASSED " + _checks.Count + " checks");
            }
            EditorApplication.ExitPlaymode();
        }
        IEnumerator Suite()
        {
            var gm = GameManager.I;
            var ui = gm.GetComponent<UIManager>();
            // Menu editing must work without any BattleManager (old ApplyUILayout dereferenced null).
            ui.menuSettingsButton.onClick.Invoke();
            ui.settingsLayoutSaveButton.onClick.Invoke();
            ui.settingsLayoutEditButton.onClick.Invoke();
            yield return null;
            var editor = FindFirstObjectByType<BattleLayoutEditor>();
            Require(editor != null && gm.Battle == null, "menu opens an independent template without a battle");
            editor.Move(0, new Vector2(0.05f, 0.04f));
            editor.Cancel();
            yield return null;
            Require(Equal(UILayoutSettings.Active, _original), "cancel preserves active layout");
            ui.settingsBackButton.onClick.Invoke();
            Require(ui.menuScreen.activeSelf, "menu settings returns to menu");

            Call(gm, "StartRun", gm.database.FindCard("火·焚尽"));
            yield return null;
            yield return null;
            var battle = gm.Battle;
            string snapshot = State(battle);
            var originalCard = ui.handContainer.GetComponentInChildren<CardView>();
            for (int i = 0; i < 3; i++)
            {
                Call(gm, "OpenPause");
                Require(ui.pauseScreen.activeSelf && ui.battleScreen.activeSelf, "pause overlays live battle " + i);
                ui.pauseSettingsButton.onClick.Invoke();
                Require(ui.settingsScreen.activeSelf, "pause opens settings " + i);
                ui.settingsBackButton.onClick.Invoke();
                Require(ui.battleScreen.activeSelf && ui.pauseScreen.activeSelf && !ui.settingsScreen.activeSelf, "settings restores battle beneath pause " + i);
                ui.pauseContinueButton.onClick.Invoke();
                Require(ui.battleScreen.activeInHierarchy && !ui.pauseScreen.activeSelf, "continue returns to battle " + i);
            }
            Require(originalCard == ui.handContainer.GetComponentInChildren<CardView>(), "ordinary settings return preserves card views");
            Require(snapshot == State(battle), "settings trips preserve battle, deck, hp, ap and turn");

            Call(gm, "OpenPause");
            ui.pauseSettingsButton.onClick.Invoke();
            ui.settingsLayoutEditButton.onClick.Invoke();
            yield return null;
            yield return null;
            editor = FindFirstObjectByType<BattleLayoutEditor>();
            Require(editor != null, "battle settings opens layout template");
            Require(editor.GetComponentsInChildren<PlayerView>(true).Length == 1, "template uses a real player view");
            Require(editor.GetComponentsInChildren<EnemyView>(true).Length > 0, "template uses real enemy views");
            Require(editor.GetComponentsInChildren<CardView>(true).Length >= 3, "template uses real fan hand");
            float aspect = ((RectTransform)ui.battleScreen.transform).rect.width / ((RectTransform)ui.battleScreen.transform).rect.height;
            Require(Mathf.Abs(editor.PreviewRoot.rect.width / editor.PreviewRoot.rect.height - aspect) < 0.01f, "template matches battle viewport aspect");
            Capture(ui, "template-before");

            var handles = editor.GetComponentsInChildren<UILayoutDragHandle>(true);
            Require(handles.Length >= 3, "template exposes draggable handles for all UI groups");
            foreach (float factor in new[] { 0.55f, 1f })
            {
                Vector3 savedScale = editor.PreviewRoot.localScale;
                editor.PreviewRoot.localScale = savedScale * factor;
                var tested = new HashSet<int>();
                foreach (var handle in handles)
                {
                    if (!tested.Add(handle.Slot)) continue;
                    Vector2 before = Position(editor.Draft, handle.Slot);
                    Vector2 delta = new Vector2(handle.Slot == 1 ? -0.012f : 0.012f, 0.018f);
                    Drag(ui, editor, handle, delta);
                    Require(Vector2.Distance(Position(editor.Draft, handle.Slot) - before, delta) < 0.002f, "pointer drag uses normalized local coordinates for slot " + handle.Slot + " at scale " + factor);
                    editor.Move(handle.Slot, -delta);
                }
                editor.PreviewRoot.localScale = savedScale;
            }
            var start = UILayoutSettings.Copy(editor.Draft);
            editor.Move(0, new Vector2(0.06f, 0.06f));
            editor.Move(1, new Vector2(-0.08f, 0.05f));
            editor.Move(2, new Vector2(0.08f, 0.08f));
            Require(Vector2.Distance(start.player, editor.Draft.player) > 0.02f && Vector2.Distance(start.enemies, editor.Draft.enemies) > 0.02f && Vector2.Distance(start.hand, editor.Draft.hand) > 0.02f, "all three UI groups move on both axes");
            Require(Equal(UILayoutSettings.Active, _original), "draft changes are isolated before save");
            var expected = UILayoutSettings.Copy(editor.Draft);
            editor.Save();
            yield return null;
            Require(Equal(UILayoutSettings.Active, expected), "save persists draft positions");
            Require(ui.settingsScreen.activeSelf, "save returns to settings");
            typeof(UILayoutSettings).GetField("_items", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, null);
            Require(Equal(UILayoutSettings.Active, expected), "saved positions reload from PlayerPrefs");
            ui.settingsBackButton.onClick.Invoke();
            ui.pauseContinueButton.onClick.Invoke();
            Require(Vector2.Distance(ui.playerAnchor.anchorMin, expected.player - new Vector2(0.16f, 0.22f)) < 0.001f, "saved player geometry matches runtime");
            Require(Vector2.Distance(ui.enemyContainer.anchorMin, expected.enemies - new Vector2(0.28f, 0.22f)) < 0.001f, "saved enemy geometry matches runtime");
            Require(Vector2.Distance(ui.handContainer.anchorMin, new Vector2(0.05f, 0) + expected.hand - new Vector2(0.5f, 0.13f)) < 0.001f, "saved hand geometry moves runtime horizontally and vertically");
            Require(snapshot == State(battle), "saving layout leaves battle state unchanged");

            Call(gm, "OpenPause");
            ui.pauseSettingsButton.onClick.Invoke();
            ui.settingsLayoutEditButton.onClick.Invoke();
            yield return null;
            editor = FindFirstObjectByType<BattleLayoutEditor>();
            editor.ResetDraft();
            var defaults = new UILayoutPresetData { name = expected.name, handScale = expected.handScale };
            Require(Equal(editor.Draft, defaults), "restore defaults affects template draft");
            editor.Move(0, new Vector2(100, -100));
            editor.Move(1, new Vector2(-100, 100));
            editor.Move(2, new Vector2(100, 100));
            Require(editor.Draft.player.x <= 0.84f && editor.Draft.player.y >= 0.22f && editor.Draft.enemies.x >= 0.29f && editor.Draft.hand.y <= 0.55f, "drag bounds keep anchors in allowed ranges");
            editor.Cancel();
            yield return null;
            Require(Equal(UILayoutSettings.Active, expected), "cancel after restoring defaults keeps saved layout");

            // Prime every FX coroutine/pool and include a dead enemy in an unfinished room.
            if (battle.enemies.Count > 1)
            {
                battle.enemies[0].hp = 0;
                Call(gm, "RefreshDynamic");
            }
            snapshot = State(battle);
            var fx = gm.GetComponent<FxManager>();
            fx.Burst(Vector2.zero, Color.red, 4, 1f);
            fx.FloatText(Vector2.zero, "验证", Color.white);
            fx.Impact(Vector2.zero, Color.yellow, 2f);
            fx.Shake(4f, 0.5f);
            // Trigger the real resolution and fullscreen handlers: each rebuild destroys the old canvas.
            int nextResolution = (_resolution + 1) % SettingsManager.AvailableWindowResolutions.Count;
            ui.settingsResolutionDropdown.onValueChanged.Invoke(nextResolution);
            yield return null; yield return null; yield return null; yield return null;
            Require(ui.settingsScreen.activeSelf, "resolution rebuild stays in settings");
            ui.settingsFullscreenButton.onClick.Invoke();
            yield return null; yield return null; yield return null; yield return null;
            Require(ui.settingsScreen.activeSelf, "fullscreen rebuild stays in settings");
            ui.settingsBackButton.onClick.Invoke();
            ui.pauseContinueButton.onClick.Invoke();
            yield return null;
            Require(ui.battleScreen.activeInHierarchy, "battle restores after resolution/fullscreen rebuild");
            Require(ui.playerAnchor.GetComponentInChildren<PlayerView>() != null, "rebuilt battle restores player");
            Require(ui.enemyContainer.GetComponentsInChildren<EnemyView>(true).Length == battle.enemies.Count, "rebuilt battle restores enemies");
            foreach (var view in ui.enemyContainer.GetComponentsInChildren<EnemyView>(true))
                if (!view.state.IsAlive()) Require(!view.gameObject.activeSelf, "dead enemies remain hidden after display rebuild");
            Require(ui.canvas.worldCamera == Camera.main, "rebuilt canvas uses main camera instead of portrait camera");
            Require(ui.handContainer.GetComponentsInChildren<CardView>().Length == battle.deck.hand.Count, "rebuilt battle restores hand");
            Require(gm.Battle == battle && snapshot == State(battle), "display rebuild keeps exact battle model and state");
            Capture(ui, "restored-battle");

            // Reuse the particle pool after destroying its former canvas.
            fx.Burst(Vector2.zero, Color.red, 4, 1f);
            fx.FloatText(Vector2.zero, "验证", Color.white);
            fx.Impact(Vector2.zero, Color.yellow, 2f);
            fx.Shake(4f, 0.1f);
            yield return null;
            Require(_error == null, "FX pool and animations survive display rebuild");
            // Prove that the returned battle is interactive, rather than just visible.
            ui.endTurnButton.onClick.Invoke();
            float deadline = Time.realtimeSinceStartup + 15f;
            while ((battle.turn < 2 || Busy(gm)) && Time.realtimeSinceStartup < deadline) yield return null;
            Require(battle.turn >= 2 && !Busy(gm), "returned battle can resolve enemy turn and draw next hand");
            Require(ui.handContainer.GetComponentsInChildren<CardView>().Length == battle.deck.hand.Count, "next turn hand remains usable");
            var attack = ui.handContainer.GetComponentInChildren<CardView>();
            var target = ui.enemyContainer.GetComponentInChildren<EnemyView>();
            Require(attack != null && attack.available && target != null, "restored battle exposes playable card and living target");
            // Keep the regression fixture away from room-clear/save rewards.
            target.state.hp = target.state.maxHp = 500;
            target.Refresh();
            int handCount = battle.deck.hand.Count;
            gm.OnCardClick(attack);
            gm.OnEnemyClick(target);
            yield return null;
            Require(battle.deck.hand.Count == handCount - 1 && target.state.hp < 500, "returned battle plays damage card and removes it from hand");
        }
        static Vector2 Position(UILayoutPresetData layout, int slot) => slot == 0 ? layout.player : slot == 1 ? layout.enemies : layout.hand;
        static void Drag(UIManager ui, BattleLayoutEditor editor, UILayoutDragHandle handle, Vector2 delta)
        {
            var rect = (RectTransform)handle.transform;
            var cam = ui.canvas.worldCamera;
            Vector3 center = rect.TransformPoint(rect.rect.center);
            Vector3 movement = editor.PreviewRoot.TransformVector(new Vector3(delta.x * editor.PreviewRoot.rect.width, delta.y * editor.PreviewRoot.rect.height, 0));
            var data = new PointerEventData(EventSystem.current)
            {
                button = PointerEventData.InputButton.Left,
                pointerId = -1,
                position = RectTransformUtility.WorldToScreenPoint(cam, center),
                pointerPressRaycast = new RaycastResult { module = ui.canvas.GetComponent<GraphicRaycaster>() }
            };
            handle.OnInitializePotentialDrag(data);
            handle.OnBeginDrag(data);
            data.position = RectTransformUtility.WorldToScreenPoint(cam, center + movement);
            handle.OnDrag(data);
            handle.OnEndDrag(data);
        }
        static bool Busy(GameManager gm) => (bool)typeof(GameManager).GetField("_busy", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(gm);
        void LogError(string condition, string trace, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert) _error = condition + "\n" + trace;
        }
        void Require(bool condition, string message)
        {
            if (!condition) throw new Exception("[BATTLE-SETTINGS] " + message);
            _checks.Add("PASS: " + message);
        }
        static void Call(GameManager gm, string name, params object[] args) => typeof(GameManager).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(gm, args);
        static bool Equal(UILayoutPresetData a, UILayoutPresetData b) => a.name == b.name && Vector2.Distance(a.player, b.player) < 0.001f && Vector2.Distance(a.enemies, b.enemies) < 0.001f && Vector2.Distance(a.hand, b.hand) < 0.001f && Mathf.Abs(a.handScale - b.handScale) < 0.001f;
        static string State(BattleManager battle)
        {
            var parts = new List<string> { battle.roomIndex.ToString(), battle.turn.ToString(), JsonUtility.ToJson(battle.player) };
            foreach (var e in battle.enemies) parts.Add(JsonUtility.ToJson(e));
            parts.Add(JsonUtility.ToJson(battle.deck));
            parts.Add(typeof(Rng).GetField("_a", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(battle.rng).ToString());
            return string.Join("|", parts);
        }
        void Capture(UIManager ui, string name)
        {
            Canvas.ForceUpdateCanvases();
            var cam = ui.canvas.worldCamera;
            if (cam == null) return;
            var target = RenderTexture.GetTemporary(Screen.width, Screen.height, 24);
            var previous = RenderTexture.active;
            var previousTarget = cam.targetTexture;
            var texture = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            try
            {
                cam.targetTexture = target; cam.Render(); RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); texture.Apply();
                File.WriteAllBytes(BattleSettingsValidation.Output + "/" + name + ".png", texture.EncodeToPNG());
            }
            finally { cam.targetTexture = previousTarget; RenderTexture.active = previous; RenderTexture.ReleaseTemporary(target); Destroy(texture); }
        }
    }
}
#endif
