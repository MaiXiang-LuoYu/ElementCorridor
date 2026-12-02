#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ElementCorridor.Editor
{
    public static class InteractionUiValidation
    {
        const string Key = "ElementCorridor.InteractionValidation";
        public const string Output = "F:/Unity/interaction-validation";
        public static void Run()
        {
            Directory.CreateDirectory(Output);
            SessionState.SetBool(Key, true);
            SessionState.SetBool(Key + ".passed", false);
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
                    new GameObject("InteractionValidation").AddComponent<InteractionValidationDriver>();
                if (state == PlayModeStateChange.EnteredEditMode)
                {
                    SessionState.SetBool(Key, false);
                    EditorApplication.Exit(SessionState.GetBool(Key + ".passed", false) ? 0 : 1);
                }
            };
        }
        public static void Passed() { SessionState.SetBool(Key + ".passed", true); }
    }

    public class InteractionValidationDriver : MonoBehaviour
    {
        IEnumerator Start()
        {
            var steps = Validate();
            while (true)
            {
                bool more;
                object current = null;
                try { more = steps.MoveNext(); if (more) current = steps.Current; }
                catch (Exception error) { Debug.LogException(error); break; }
                if (!more) break;
                yield return current;
            }
            EditorApplication.ExitPlaymode();
        }
        static void Require(bool value, string message)
        {
            if (!value) throw new Exception("[INTERACTION] " + message);
        }
        static object Call(object obj, string name, params object[] args)
        {
            return obj.GetType().GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(obj, args);
        }
        static T Field<T>(object obj, string name)
        {
            return (T)obj.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(obj);
        }
        IEnumerator Validate()
        {
            yield return null;
            yield return null;
            var gm = FindFirstObjectByType<GameManager>();
            var ui = FindFirstObjectByType<UIManager>();
            ui.menuSettingsButton.onClick.Invoke();
            yield return null;
            var dropdown = ui.settingsResolutionDropdown;
            Require(dropdown != null && dropdown.options.Count > 4, "More window size choices required");
            var sizes = SettingsManager.AvailableWindowResolutions;
            for (int i = 1; i < sizes.Count; i++)
                Require((long)sizes[i - 1].x * sizes[i - 1].y >= (long)sizes[i].x * sizes[i].y,
                    "Resolution choices must descend by pixel area");
            dropdown.Show();
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
            var list = dropdown.transform.Find("Dropdown List");
            Require(list != null, "Dropdown must open");
            var corners = new Vector3[4];
            ((RectTransform)list).GetWorldCorners(corners);
            foreach (var corner in corners)
            {
                var p = RectTransformUtility.WorldToScreenPoint(ui.canvas.worldCamera, corner);
                Require(p.x >= -1 && p.x <= Screen.width + 1 && p.y >= -1 && p.y <= Screen.height + 1,
                    "Dropdown must stay inside the screen: " + p);
            }
            var toggles = list.GetComponentsInChildren<Toggle>();
            Require(toggles.Length == sizes.Count, "Every resolution must be selectable");
            var item = toggles[0];
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            var feedback = item.GetComponent<UiInteractionFeedback>();
            Require(feedback != null, "Dropdown items need feedback");
            feedback.OnPointerEnter(pointer);
            yield return new WaitForSecondsRealtime(0.12f);
            var shade = item.transform.Find("InteractionShade").GetComponent<Image>();
            Require(shade.color.a > 0.05f, "Hover should darken option");
            float hoverAlpha = shade.color.a;
            feedback.OnPointerDown(pointer);
            yield return new WaitForSecondsRealtime(0.1f);
            Require(shade.color.a > hoverAlpha, "Press should be deeper than hover");
            feedback.OnPointerExit(pointer);
            yield return new WaitForSecondsRealtime(0.15f);
            Require(shade.color.a < 0.01f, "Hover shade should recover on exit");
            float oldFont = Ui.FontScale;
            Ui.FontScale = 1.3f;
            Ui.ApplyFontScale(ui.canvas.transform);
            Canvas.ForceUpdateCanvases();
            foreach (var text in list.GetComponentsInChildren<Text>())
                Require(text.preferredHeight <= text.rectTransform.rect.height + 2, "Dropdown text clipped: " + text.text);
            Capture(ui, "resolution-dropdown");
            Ui.FontScale = oldFont;
            Ui.ApplyFontScale(ui.canvas.transform);
            dropdown.Hide();
            yield return new WaitForSecondsRealtime(0.2f);
            int originalIndex = SettingsManager.ResolutionIndex;
            int nextIndex = (originalIndex + 1) % sizes.Count;
            try
            {
                dropdown.value = nextIndex;
                yield return null;
                yield return null;
                yield return null;
                Require(SettingsManager.ResolutionIndex == nextIndex, "Selecting resolution must apply choice");
                Require(ui.settingsScreen.activeSelf && ui.settingsResolutionDropdown.value == nextIndex,
                    "Rebuilt settings must retain selected resolution");
            }
            finally
            {
                SettingsManager.SetResolutionIndex(originalIndex);
                ui.RebuildAll();
                Call(gm, "BindButtons");
                ui.ShowOnly(ui.settingsScreen);
            }
            yield return null;
            yield return null;
            var button = ui.settingsBackButton;
            var buttonFeedback = button.GetComponent<UiInteractionFeedback>();
            Require(buttonFeedback != null, "Menu buttons need feedback");
            var sfx = SfxManager.I;
            bool oldMuted = sfx.muted;
            float oldVolume = sfx.volume;
            sfx.muted = false;
            sfx.volume = 0.7f;
            sfx.Click();
            var clip = Field<AudioClip>(sfx, "_clickClip");
            Require(clip != null && clip.length < 0.08f, "Click sound must be short and cached");
            var samples = new float[clip.samples];
            clip.GetData(samples, 0);
            Require(Mathf.Abs(samples[0]) < 0.001f && Mathf.Abs(samples[samples.Length - 1]) < 0.001f,
                "Click waveform must fade in and out");
            sfx.muted = oldMuted;
            sfx.volume = oldVolume;
            ui.settingsBackButton.onClick.Invoke();
            Call(gm, "StartRun", gm.database.FindCard("火·焚尽"));
            yield return null;
            yield return null;
            var enemies = ui.enemyContainer.GetComponentsInChildren<EnemyView>();
            Require(enemies.Length > 0, "Battle enemy required");
            var enemy = enemies[0];
            enemy.OnPointerClick(pointer);
            var selected = Field<GameObject>(enemy, "_sel");
            Require(selected.activeSelf, "Enemy click must select");
            Require(selected.GetComponent<Image>().color.a == 0 && selected.GetComponent<Outline>() != null,
                "Enemy selection must be an outline with transparent center");
            Capture(ui, "enemy-selected");
            Call(gm, "ClearSelectionOutside", RectTransformUtility.WorldToScreenPoint(ui.canvas.worldCamera, enemy.transform.position));
            Require(selected.activeSelf, "Clicking enemy must not be mistaken for outside");
            enemy.OnPointerClick(pointer);
            Require(!selected.activeSelf, "Clicking selected enemy must cancel");
            enemy.OnPointerClick(pointer);
            Call(gm, "ClearSelectionOutside", new Vector2(-10, -10));
            Require(!selected.activeSelf && Field<EnemyView>(gm, "_selectedTarget") == null,
                "Click outside must clear enemy selection");
            enemy.OnPointerClick(pointer);
            Call(gm, "ClearSelectionOutside", new Vector2(8, 8));
            Require(!selected.activeSelf, "Clicking battle background must clear selection");
            enemy.OnPointerClick(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Right });
            Require(!selected.activeSelf, "Right click must not select enemy");
            enemy.OnPointerClick(pointer);
            var hand = ui.handContainer.GetComponentsInChildren<CardView>();
            Require(hand.Length > 0, "Hand required");
            gm.OnCardClick(hand[0]);
            Require(!selected.activeSelf, "Selecting a card must clear stale enemy highlight");
            Call(gm, "ClearSelection");
            Capture(ui, "enemy-cleared");
            File.WriteAllText(InteractionUiValidation.Output + "/passed.txt",
                "Passed: descending resolution list (" + sizes.Count + "), dropdown bounds / 130% font, hover / press / exit, cached faded click, enemy transparent border / reclick / outside cancel / right click / card selection.");
            Debug.Log("[INTERACTION] PASSED choices=" + sizes.Count);
            InteractionUiValidation.Passed();
        }
        static void Capture(UIManager ui, string name)
        {
            Canvas.ForceUpdateCanvases();
            var cam = ui.canvas.worldCamera;
            var target = RenderTexture.GetTemporary(Screen.width, Screen.height, 24);
            var previous = cam.targetTexture;
            var active = RenderTexture.active;
            cam.targetTexture = target;
            cam.Render();
            RenderTexture.active = target;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
            File.WriteAllBytes(InteractionUiValidation.Output + "/" + name + ".png", image.EncodeToPNG());
            Destroy(image);
            cam.targetTexture = previous;
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(target);
        }
    }
}
#endif
