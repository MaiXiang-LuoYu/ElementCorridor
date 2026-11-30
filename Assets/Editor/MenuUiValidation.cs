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
    public static class MenuUiValidation
    {
        const string Key = "ElementCorridor.MenuUiValidation";
        public const string Output = "F:/Unity/menu-ui-validation";

        public static void Run()
        {
            Directory.CreateDirectory(Output);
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
                    new GameObject("MenuUiValidation").AddComponent<MenuUiValidationDriver>();
                if (state == PlayModeStateChange.EnteredEditMode)
                {
                    SessionState.SetBool(Key, false);
                    EditorApplication.Exit(File.Exists(Output + "/passed.txt") ? 0 : 1);
                }
            };
        }
    }

    public class MenuUiValidationDriver : MonoBehaviour
    {
        IEnumerator Start()
        {
            yield return null;
            yield return null;
            try
            {
                var ui = FindFirstObjectByType<UIManager>();
                Canvas.ForceUpdateCanvases();
                var start = (RectTransform)ui.menuStartButton.transform;
                var shop = (RectTransform)ui.menuShopButton.transform;
                var settings = (RectTransform)ui.menuSettingsButton.transform;
                Require(start.position.y > shop.position.y && shop.position.y > settings.position.y,
                    "Main menu must be vertical");
                Capture(ui, "menu");
                ui.menuSettingsButton.onClick.Invoke();
                Require(ui.settingsScreen.activeSelf, "Settings button must open settings");
                Canvas.ForceUpdateCanvases();
                ValidateBounds(ui);
                Capture(ui, "settings");
                // Preview the largest supported font without changing the player's saved preferences.
                float previous = Ui.FontScale;
                Ui.FontScale = 1.3f;
                Ui.ApplyFontScale(ui.canvas.transform);
                Canvas.ForceUpdateCanvases();
                foreach (var text in ui.settingsScreen.GetComponentsInChildren<Text>())
                    Require(text.preferredHeight <= text.rectTransform.rect.height + 2,
                        "Text overflows vertically: " + text.name + " / " + text.text);
                Capture(ui, "settings-large-font");
                Ui.FontScale = previous;
                Ui.ApplyFontScale(ui.canvas.transform);
                ui.settingsBackButton.onClick.Invoke();
                Require(ui.menuScreen.activeSelf, "Back button must return to menu");
                File.WriteAllText(MenuUiValidation.Output + "/passed.txt", "Menu, settings bounds, maximum font and navigation passed.");
                Debug.Log("[MENU-UI] PASSED " + Screen.width + "x" + Screen.height);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
            }
            EditorApplication.ExitPlaymode();
        }

        static void Require(bool condition, string message)
        {
            if (!condition) throw new Exception("[MENU-UI] " + message);
        }

        static void ValidateBounds(UIManager ui)
        {
            var corners = new Vector3[4];
            foreach (var button in ui.settingsScreen.GetComponentsInChildren<Button>())
            {
                ((RectTransform)button.transform).GetWorldCorners(corners);
                foreach (var corner in corners)
                {
                    var point = RectTransformUtility.WorldToScreenPoint(ui.canvas.worldCamera, corner);
                    Require(point.x >= 0 && point.x <= Screen.width && point.y >= 0 && point.y <= Screen.height,
                        "Button outside screen: " + button.name);
                }
            }
        }

        static void Capture(UIManager ui, string name)
        {
            Canvas.ForceUpdateCanvases();
            var cam = ui.canvas.worldCamera;
            var target = RenderTexture.GetTemporary(Screen.width, Screen.height, 24);
            var previousTarget = cam.targetTexture;
            var previousActive = RenderTexture.active;
            cam.targetTexture = target;
            cam.Render();
            RenderTexture.active = target;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
            File.WriteAllBytes(MenuUiValidation.Output + "/" + name + ".png", image.EncodeToPNG());
            DestroyImmediate(image);
            cam.targetTexture = previousTarget;
            RenderTexture.active = previousActive;
            RenderTexture.ReleaseTemporary(target);
        }
    }
}
#endif
