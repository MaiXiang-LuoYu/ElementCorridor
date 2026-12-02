#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ElementCorridor.Editor
{
    public static class SettingsScrollValidation
    {
        const string Key = "ElementCorridor.SettingsScrollValidation";
        public const string Output = "F:/Unity/Temp/settings-scroll-validation";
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
                    new GameObject("SettingsScrollValidation").AddComponent<SettingsScrollValidationDriver>();
                if (state == PlayModeStateChange.EnteredEditMode)
                {
                    SessionState.SetBool(Key, false);
                    EditorApplication.Exit(File.Exists(Output + "/passed.txt") ? 0 : 1);
                }
            };
        }
    }
    public class SettingsScrollValidationDriver : MonoBehaviour
    {
        IEnumerator Start()
        {
            yield return null;
            yield return null;
            try
            {
                var ui = FindFirstObjectByType<UIManager>();
                ui.menuSettingsButton.onClick.Invoke();
                Canvas.ForceUpdateCanvases();
                var resolutions = SettingsManager.AvailableWindowResolutions;
                Require(resolutions.Count >= 20, "Common window sizes are listed");
                Require(resolutions[0] == new Vector2Int(2560, 1440), "Largest option is 2K");
                Require(resolutions[resolutions.Count - 1] == new Vector2Int(960, 600), "Smallest option is 960x600");
                Require(ui.settingsResolutionDropdown.options.Count == resolutions.Count, "Dropdown includes every size");
                for (int i = 0; i < resolutions.Count; i++)
                {
                    Require(ui.settingsResolutionDropdown.options[i].text == resolutions[i].x + " × " + resolutions[i].y, "Dropdown label matches size");
                    if (i > 0) Require((long)resolutions[i - 1].x * resolutions[i - 1].y >= (long)resolutions[i].x * resolutions[i].y, "Sizes are descending");
                }
                Debug.Log("[WINDOW-SIZES] PASSED " + resolutions.Count + " options: 2560x1440 to 960x600");
                var scroll = ui.settingsScreen.GetComponentInChildren<ScrollRect>();
                Require(scroll != null && scroll.vertical && !scroll.horizontal, "Vertical scrolling exists");
                Require(scroll.verticalScrollbar != null, "Scrollbar exists");
                Require(scroll.viewport.GetComponent<RectMask2D>() != null, "Viewport clips content");
                Require(scroll.content.rect.height > scroll.viewport.rect.height, "Content exceeds fixed viewport");
                Require(!ui.settingsBackButton.transform.IsChildOf(scroll.content), "Back button is fixed");
                Vector3 backPosition = ui.settingsBackButton.transform.position;
                scroll.verticalNormalizedPosition = 1;
                Canvas.ForceUpdateCanvases();
                Require(Inside(scroll.viewport, ui.settingsFullscreenButton.GetComponent<RectTransform>()), "First option visible at top");
                Capture(ui, "top");
                scroll.verticalNormalizedPosition = 0;
                Canvas.ForceUpdateCanvases();
                Require(Inside(scroll.viewport, ui.settingsLayoutHint.rectTransform), "Last hint visible at bottom");
                Require(Inside(scroll.viewport, ui.settingsLayoutEditButton.GetComponent<RectTransform>()), "Last controls visible at bottom");
                Require(Vector3.Distance(backPosition, ui.settingsBackButton.transform.position) < 0.01f, "Back stays fixed while scrolling");
                Capture(ui, "bottom");
                ui.settingsBackButton.onClick.Invoke();
                Require(ui.menuScreen.activeSelf, "Back navigation works");
                File.WriteAllText(SettingsScrollValidation.Output + "/passed.txt", "PASS: fixed viewport, vertical scrollbar, clipping, top/bottom options, fixed back button and navigation. Resolution: " + Screen.width + "x" + Screen.height);
                Debug.Log("[SETTINGS-SCROLL] PASSED");
            }
            catch (Exception ex) { Debug.LogException(ex); }
            EditorApplication.ExitPlaymode();
        }
        static bool Inside(RectTransform viewport, RectTransform item)
        {
            var corners = new Vector3[4]; item.GetWorldCorners(corners);
            foreach (var corner in corners)
            {
                Vector3 local = viewport.InverseTransformPoint(corner);
                if (local.x < viewport.rect.xMin - 2 || local.x > viewport.rect.xMax + 2 || local.y < viewport.rect.yMin - 2 || local.y > viewport.rect.yMax + 2) return false;
            }
            return true;
        }
        static void Require(bool condition, string message) { if (!condition) throw new Exception("[SETTINGS-SCROLL] " + message); }
        static void Capture(UIManager ui, string name)
        {
            if (ui.canvas.worldCamera == null) return;
            var camera = ui.canvas.worldCamera;
            var target = RenderTexture.GetTemporary(Screen.width, Screen.height, 24);
            var previous = RenderTexture.active;
            var previousTarget = camera.targetTexture;
            var texture = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target; camera.Render(); RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); texture.Apply();
                File.WriteAllBytes(SettingsScrollValidation.Output + "/" + name + ".png", texture.EncodeToPNG());
            }
            finally { camera.targetTexture = previousTarget; RenderTexture.active = previous; RenderTexture.ReleaseTemporary(target); Destroy(texture); }
        }
    }
}
#endif
