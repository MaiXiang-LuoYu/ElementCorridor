// ============================================================
// ScreenshotDriver.cs —— 运行时截图驱动（仅 Editor 编译）
// 位于运行时程序集，确保 AddComponent 可靠；进入 Play 模式后由协程驱动。
// 用 RenderTexture + ReadPixels 同步截图（batchmode 下 ScreenCapture 会静默失败）。
// 仅在 run=true 或检测到 active.flag 时生效。
// ============================================================
#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace ElementCorridor
{
    public class ScreenshotDriver : MonoBehaviour
    {
        public bool run;
        public string dir = "F:/Unity/shots";
        const string ActiveFlag = "F:/Unity/shots/active.flag";

        IEnumerator Start()
        {
            if (!run && File.Exists(ActiveFlag)) run = true;
            if (!run) yield break;

            int W = Screen.width;
            int H = Screen.height;
            Debug.Log($"[SHOT] screen {W}x{H}");

            yield return null;
            var gm = GameManager.I;

            yield return Capture("01_menu.png", W, H);

            Invoke(gm, "OpenPick");
            yield return null;
            yield return Capture("02_pick.png", W, H);

            var card = gm.database.FindCard("火·焚尽");
            CallPrivate(gm, "StartRun", card);
            yield return null;
            yield return Capture("03_battle.png", W, H);

            Invoke(gm, "BackToMenu");
            yield return null;
            Invoke(gm, "OpenMetaShop");
            yield return null;
            yield return Capture("04_shop.png", W, H);

            File.WriteAllText(dir + "/done.flag", "done");
            EditorApplication.ExitPlaymode();
        }

        IEnumerator Capture(string name, int W, int H)
        {
            yield return null;  // 让界面完成一帧布局/渲染
            var cam = Camera.main;
            if (cam == null) cam = FindFirstObjectByType<Camera>();
            var rt = RenderTexture.GetTemporary(W, H, 24, RenderTextureFormat.ARGB32);
            var prevTarget = cam.targetTexture;
            var prevActive = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            var path = dir + "/" + name;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            DestroyImmediate(tex);
            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            RenderTexture.ReleaseTemporary(rt);
            Debug.Log("[SHOT] saved " + path);
        }

        static void Invoke(object obj, string method)
        {
            obj.GetType().GetMethod(method,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                .Invoke(obj, null);
        }

        static void CallPrivate(object obj, string method, object arg)
        {
            obj.GetType().GetMethod(method,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                .Invoke(obj, new[] { arg });
        }
    }
}
#endif
