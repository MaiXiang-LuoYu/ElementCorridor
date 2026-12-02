// ============================================================
// ScreenshotTest.cs —— 运行时截图验证入口（Editor）
// 菜单：元素回廊 > 运行截图验证
// 添加 ScreenshotDriver 并进入 Play 模式；Driver 完成后自动退出。
// ============================================================
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ElementCorridor.Editor
{
    [InitializeOnLoad]
    public static class ScreenshotTest
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string OutDir = "F:/Unity/shots";
        const string ActiveFlag = "F:/Unity/shots/active.flag";

        static ScreenshotTest()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        [MenuItem("元素回廊/运行截图验证")]
        public static void RunShots()
        {
            EditorSettings.enterPlayModeOptionsEnabled = false;  // 正常 reload domain，避免后续强制 reload 中断协程

            if (Directory.Exists(OutDir)) Directory.Delete(OutDir, true);
            Directory.CreateDirectory(OutDir);
            File.WriteAllText(ActiveFlag, "active");

            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.EnterPlaymode();
        }

        static void OnPlayModeChanged(PlayModeStateChange c)
        {
            if (c == PlayModeStateChange.EnteredPlayMode && File.Exists(ActiveFlag))
            {
                // 截图驱动只在编辑器存在，运行时动态挂载，避免进入玩家包
                var go = new GameObject("ScreenshotDriver");
                go.AddComponent<ScreenshotDriver>().run = true;
            }
            if (c == PlayModeStateChange.EnteredEditMode && File.Exists(ActiveFlag))
            {
                File.Delete(ActiveFlag);
                if (Array.Exists(Environment.GetCommandLineArgs(), a => a == "-batchmode"))
                {
                    EditorApplication.Exit(0);
                }
            }
        }
    }
}
