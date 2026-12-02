// ============================================================
// ResolutionTest.cs —— 多分辨率探查入口（Editor）
// ============================================================
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ElementCorridor.Editor
{
    public static class ResolutionTest
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string Flag = "F:/Unity/resshots/active.flag";

        [MenuItem("元素回廊/探查分辨率")]
        public static void RunProbe()
        {
            EditorSettings.enterPlayModeOptionsEnabled = false;
            if (Directory.Exists("F:/Unity/resshots")) Directory.Delete("F:/Unity/resshots", true);
            Directory.CreateDirectory("F:/Unity/resshots");
            File.WriteAllText(Flag, "active");

            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        static void Hook()
        {
            EditorApplication.playModeStateChanged -= OnChange;
            EditorApplication.playModeStateChanged += OnChange;
        }

        static void OnChange(PlayModeStateChange c)
        {
            if (c == PlayModeStateChange.EnteredPlayMode && File.Exists(Flag))
            {
                var go = new GameObject("ResolutionDriver");
                var d = go.AddComponent<ResolutionDriver>();
                d.run = true;
            }
            if (c == PlayModeStateChange.EnteredEditMode && File.Exists(Flag))
            {
                File.Delete(Flag);
                if (Array.Exists(Environment.GetCommandLineArgs(), a => a == "-batchmode"))
                    EditorApplication.Exit(0);
            }
        }
    }
}
