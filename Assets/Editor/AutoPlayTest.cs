// ============================================================
// AutoPlayTest.cs —— 运行时自动对局入口（Editor）
// 菜单：元素回廊 > 运行自动对局
// 给 GameManager 挂 RuntimeAutoPlayer，进入 Play 模式自动玩完整一局。
// ============================================================
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ElementCorridor.Editor
{
    [InitializeOnLoad]
    public static class AutoPlayTest
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string OutDir = "F:/Unity/shots";
        const string AutoFlag = "F:/Unity/shots/auto.flag";

        static AutoPlayTest()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        [MenuItem("元素回廊/运行自动对局")]
        public static void RunAutoPlay()
        {
            EditorSettings.enterPlayModeOptionsEnabled = false;

            if (!Directory.Exists(OutDir)) Directory.CreateDirectory(OutDir);
            if (File.Exists(AutoFlag)) File.Delete(AutoFlag);

            EditorSceneManager.OpenScene(ScenePath);
            var gm = (GameManager)UnityEngine.Object.FindObjectOfType(typeof(GameManager));
            if (gm.GetComponent<RuntimeAutoPlayer>() == null)
                gm.gameObject.AddComponent<RuntimeAutoPlayer>();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());

            File.WriteAllText(AutoFlag, "active");
            EditorApplication.EnterPlaymode();
        }

        static void OnPlayModeChanged(PlayModeStateChange c)
        {
            if (c == PlayModeStateChange.EnteredEditMode && File.Exists(AutoFlag))
            {
                File.Delete(AutoFlag);
                if (Array.Exists(Environment.GetCommandLineArgs(), a => a == "-batchmode"))
                {
                    EditorApplication.Exit(0);
                }
            }
        }
    }
}
