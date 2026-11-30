// ============================================================
// Ui.cs —— UI 尺寸/字号缩放（保证任意分辨率下文字清晰）
// 说明：CanvasScaler 缩放画布会让文字位图被二次采样而发糊。
// 这里改为“画布 1:1 像素”，由代码按屏幕高度换算所有尺寸与字号，
// 文字始终以最终像素大小栅格化，因此不会再糊。
// ============================================================
using UnityEngine;
using UnityEngine.UI;

namespace ElementCorridor
{
    public static class Ui
    {
        public static float FontScale = 1f;
        public static float EnemyScale = 1f;
        public static float PlayerScale = 1f;
        public const float DesignWidth = 1600f;
        // 设计基准按 750 高度换算：相比 900 基准整体放大约 20%，
        // 让小窗口下文字和立绘也足够大、看得清。
        public const float DesignHeight = 750f;
        // 主要内容的横向临界宽度（手牌/敌人区域）
        const float MinContentWidth = 1060f;

        /// <summary>设计像素 → 实际像素 的比例。</summary>
        public static float S { get; private set; } = 1f;

        public static void Refresh()
        {
            // 以 900 设计高度为基准等比放大/缩小；再按宽度限制，避免窄窗口横向溢出
            float s = Screen.height / DesignHeight;
            s = Mathf.Min(s, Screen.width / MinContentWidth);
            S = Mathf.Clamp(s, 0.5f, 3f);
        }

        public static float Px(float designPx)
        {
            // 取整到整像素：避免 UI 矩形落在半像素上被重采样，产生毛边/发虚。
            return Mathf.Round(designPx * S);
        }

        public static int Font(int designPx)
        {
            return Mathf.Max(9, Mathf.RoundToInt(designPx * S * FontScale));
        }

        /// <summary>登记一个 Text 的设计字号，设置变化时可统一刷新。</summary>
        public static void TagFont(Text t, int designPx)
        {
            if (t == null) return;
            t.fontSize = Font(designPx);
            var tag = t.GetComponent<FontScaleTag>();
            if (tag == null) tag = t.gameObject.AddComponent<FontScaleTag>();
            tag.designPx = designPx;
        }

        public static void ApplyFontScale(Transform root)
        {
            if (root == null) return;
            foreach (var tag in root.GetComponentsInChildren<FontScaleTag>(true))
                tag.Apply();
        }

        public static Vector2 V(float x, float y)
        {
            return new Vector2(Mathf.Round(x * S), Mathf.Round(y * S));
        }

        public static Vector2 V(Vector2 v)
        {
            return new Vector2(Mathf.Round(v.x * S), Mathf.Round(v.y * S));
        }

        public static Vector3 V3(Vector2 v)
        {
            return new Vector3(Mathf.Round(v.x * S), Mathf.Round(v.y * S), 0f);
        }
    }

    public class FontScaleTag : MonoBehaviour
    {
        public int designPx = 12;

        public void Apply()
        {
            var text = GetComponent<Text>();
            if (text != null) text.fontSize = Ui.Font(designPx);
        }
    }
}
