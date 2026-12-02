// ============================================================
// ResolutionDriver.cs —— 多分辨率适配验证（仅 Editor）
// 把相机渲染到不同尺寸的 RenderTexture，逐分辨率截主菜单与战斗图。
// ============================================================
#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace ElementCorridor
{
    public class ResolutionDriver : MonoBehaviour
    {
        public bool run;
        public string dir = "F:/Unity/resshots";
        readonly (int w, int h, string label)[] _res =
        {
            (1920, 1080, "1080p"),
            (1280, 720, "720p"),
            (2560, 1080, "ultrawide"),
            (1024, 768, "43"),
            (1920, 1200, "1610"),
        };

        IEnumerator Start()
        {
            if (!run) yield break;
            yield return null;

            var canvas = FindAnyObjectByType<Canvas>();
            var cam = canvas.worldCamera;
            if (cam == null) cam = Camera.main;
            var gm = GameManager.I;

            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);

            foreach (var (w, h, label) in _res)
            {
                var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
                cam.targetTexture = rt;
                yield return null;
                yield return null;

                // 主菜单
                cam.Render();
                Save(rt, w, h, $"menu_{label}.png");

                // 进入战斗（火元素）
                Invoke(gm, "OpenPick");
                yield return null;
                var card = gm.database.FindCard("火·焚尽");
                CallPrivate(gm, "StartRun", card);
                yield return null;
                yield return null;
                cam.Render();
                Save(rt, w, h, $"battle_{label}.png");

                // 返回主菜单
                Invoke(gm, "BackToMenu");
                yield return null;

                cam.targetTexture = null;
                RenderTexture.ReleaseTemporary(rt);
                yield return null;
            }

            File.WriteAllText(dir + "/done.flag", "done");
            UnityEditor.EditorApplication.ExitPlaymode();
        }

        void Save(RenderTexture rt, int w, int h, string name)
        {
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes($"{dir}/{name}", tex.EncodeToPNG());
            DestroyImmediate(tex);
            RenderTexture.active = null;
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
