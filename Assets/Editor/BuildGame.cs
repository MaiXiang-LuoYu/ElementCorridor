// ============================================================
// BuildGame.cs —— 一键打包 Windows 试玩版
// 菜单：元素回廊 > 打包 Windows 试玩版
// 批处理：Unity -batchmode -projectPath <项目> -executeMethod ElementCorridor.Editor.BuildGame.BuildWindows -quit
// ============================================================
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ElementCorridor.Editor
{
    public static class BuildGame
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string ReleaseRoot = "F:/Unity/Release/元素回廊v0.11";
        const string ExeName = "ElementCorridor.exe";

        [MenuItem("元素回廊/打包 Windows 试玩版")]
        public static void BuildWindows()
        {
            ConfigurePlayer();
            CleanScene();

            if (Directory.Exists(ReleaseRoot)) Directory.Delete(ReleaseRoot, true);
            Directory.CreateDirectory(ReleaseRoot);

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = ReleaseRoot + "/" + ExeName,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary s = report.summary;
            Debug.Log("[BUILD] result=" + s.result + " size=" + s.totalSize +
                      " time=" + s.totalTime + " output=" + ReleaseRoot);

            if (s.result != BuildResult.Succeeded)
                throw new Exception("打包失败：" + s.result);

            File.WriteAllText(ReleaseRoot + "/操作说明.txt",
                "元素回廊 v0.11 · 试玩版\r\n" +
                "========================\r\n\r\n" +
                "启动方式\r\n" +
                "  双击 " + ExeName + " 即可直接开始游戏。\r\n" +
                "  首次启动 Windows 可能提示“已保护你的电脑”，点击“更多信息”→“仍要运行”即可。\r\n\r\n" +
                "运行环境\r\n" +
                "  Windows 10 / 11 64 位\r\n" +
                "  默认窗口 1280×720，可在设置中调整显示模式和窗口大小。\r\n\r\n" +
                "操作\r\n" +
                "  鼠标左键：点击手牌选中，再点击敌人出牌；也可直接把手牌拖到敌人身上\r\n" +
                "  数字键 1-9/0：选择手牌；选中目标型卡后按敌人编号选择/确认目标\r\n" +
                "  A/D 或左右方向键：切换目标型手牌；Enter/空格：确认目标\r\n" +
                "  结束回合：右侧按钮\r\n" +
                "  简介 / 详细：切换卡牌描述\r\n" +
                "  卡池背包：左下角\r\n" +
                "  Esc：暂停菜单（继续 / 设置 / 重新开始 / 返回主界面）\r\n" +
                "  设置 → 打开模板战斗 · 拖动调整：拖动主角、敌人区域和手牌，保存后生效；Esc 取消\r\n\r\n" +
                "存档\r\n" +
                "  余烬与商店解锁会自动保存在本机，无需联网。\r\n");

            Debug.Log("[BUILD] 完成，可运行：" + ReleaseRoot + "/" + ExeName);
        }

        static void CleanScene()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var gm = UnityEngine.Object.FindFirstObjectByType<GameManager>();
            if (gm != null)
            {
                // 这些是仅编辑器用的测试组件，不能带进玩家包，
                // 否则构建后会出现 Missing Script / 序列化布局不一致。
                foreach (var c in gm.GetComponents<MonoBehaviour>())
                {
                    if (c == null) continue;
                    string tn = c.GetType().Name;
                    if (tn == "ScreenshotDriver" || tn == "RuntimeAutoPlayer" ||
                        tn == "QaShots" || tn == "PlayerShotDriver" || tn == "EnemyTurnProbe")
                    {
                        UnityEngine.Object.DestroyImmediate(c, true);
                    }
                }
            }
            EditorSceneManager.SaveScene(scene);
        }

        static void ConfigurePlayer()
        {
            PlayerSettings.productName = "元素回廊";
            PlayerSettings.companyName = "ElementCorridor";
            PlayerSettings.bundleVersion = "0.11";
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.resizableWindow = false;
            AssetDatabase.SaveAssets();
        }
    }
}
