// ============================================================
// FxShotDriver.cs —— 攻击特效截图（仅 Editor）
// 进入战斗后出一张牌，在特效生成的几帧内连续截图，
// 验证攻击粒子、伤害飘字、受击表现。
// ============================================================
#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ElementCorridor
{
    public class FxShotDriver : MonoBehaviour
    {
        public bool run;
        public string dir = "F:/Unity/fxshots";
        const string Flag = "F:/Unity/fxshots/active.flag";
        const int W = 1280;
        const int H = 720;

        IEnumerator Start()
        {
            if (!run && File.Exists(Flag)) run = true;
            if (!run) yield break;
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);

            yield return null;
            var gm = GameManager.I;
            var ui = FindFirstObjectByType<UIManager>();

            Invoke(gm, "OpenPick");
            yield return null;
            var card = gm.database.FindCard("火·焚尽");
            CallPrivate(gm, "StartRun", card);
            yield return null;
            yield return null;

            CardView first = ui.handContainer.GetComponentInChildren<CardView>();
            EnemyView enemy = ui.enemyContainer.GetComponentsInChildren<EnemyView>()[0];
            gm.OnCardClick(first);
            gm.OnEnemyClick(enemy);

            yield return null;
            DumpFx(ui);
            // 特效生成后连续截图
            yield return Capture("01_fx.png");
            yield return null;
            DumpFx(ui);
            yield return Capture("02_fx.png");
            yield return null;
            yield return Capture("03_fx.png");

            File.WriteAllText(dir + "/done.flag", "done");
            EditorApplication.ExitPlaymode();
        }

        IEnumerator Capture(string name)
        {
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
            File.WriteAllBytes(dir + "/" + name, tex.EncodeToPNG());
            DestroyImmediate(tex);
            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            RenderTexture.ReleaseTemporary(rt);
            yield return null;
        }

        static void DumpFx(UIManager ui)
        {
            File.AppendAllText("F:/Unity/fxshots/dump.txt", "--- fx children ---\n");
            foreach (var ch in ui.fxLayer.GetComponentsInChildren<Transform>(true))
            {
                if (ch == ui.fxLayer) continue;
                var rt = ch as RectTransform;
                string txt = "";
                var t = ch.GetComponent<Text>();
                if (t != null) txt = " text='" + t.text + "' color=" + t.color + " size=" + t.fontSize;
                File.AppendAllText("F:/Unity/fxshots/dump.txt",
                    ch.name + " active=" + ch.gameObject.activeSelf +
                    " anchoredPos=" + (rt != null ? rt.anchoredPosition.ToString() : "?") +
                    " size=" + (rt != null ? rt.sizeDelta.ToString() : "?") + txt + "\n");
            }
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
