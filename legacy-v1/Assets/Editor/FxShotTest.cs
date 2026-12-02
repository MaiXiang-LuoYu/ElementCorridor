// ============================================================
// FxShotTest.cs —— 攻击特效截图入口（Editor）
// 菜单：元素回廊 > 运行特效截图
// ============================================================
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ElementCorridor.Editor
{
    [InitializeOnLoad]
    public static class FxShotTest
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string ActiveFlag = "F:/Unity/fxshots/active.flag";

        static FxShotTest()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        [MenuItem("元素回廊/运行特效截图")]
        public static void RunFxShots()
        {
            EditorSettings.enterPlayModeOptionsEnabled = false;
            if (Directory.Exists("F:/Unity/fxshots"))
                Directory.Delete("F:/Unity/fxshots", true);
            Directory.CreateDirectory("F:/Unity/fxshots");

            EditorSceneManager.OpenScene(ScenePath);
            var gm = (GameManager)UnityEngine.Object.FindObjectOfType(typeof(GameManager));
            if (gm.GetComponent<FxShotDriver>() == null)
                gm.gameObject.AddComponent<FxShotDriver>();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());

            File.WriteAllText(ActiveFlag, "active");
            EditorApplication.EnterPlaymode();
        }

        static void OnPlayModeChanged(PlayModeStateChange c)
        {
            if (c == PlayModeStateChange.EnteredEditMode && File.Exists(ActiveFlag))
            {
                File.Delete(ActiveFlag);
                if (Array.Exists(Environment.GetCommandLineArgs(), a => a == "-batchmode"))
                    EditorApplication.Exit(0);
            }
        }
    }
}
