// ============================================================
// FxManager.cs —— 特效：屏幕震动、粒子迸发、伤害飘字
// 全部基于 UGUI（Image / Text），无需外部素材。
// ============================================================
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ElementCorridor
{
    public class FxManager : MonoBehaviour
    {
        public static FxManager I;
        public RectTransform fxLayer;          // 特效层（全屏）
        RectTransform _shakeRoot;

        Sprite _dot;
        readonly List<Image> _pool = new List<Image>();

        void Awake()
        {
            I = this;
            _dot = CreateDotSprite();
        }

        public void SetShakeRoot(RectTransform root)
        {
            _shakeRoot = root;
        }

        // Canvas rebuilds destroy every pooled Image and animation target.
        public void ReleaseUI()
        {
            StopAllCoroutines();
            _pool.Clear();
            fxLayer = null;
            _shakeRoot = null;
        }

        // ===== 屏幕震动 =====
        public void Shake(float amount, float duration)
        {
            if (_shakeRoot == null) return;
            StartCoroutine(ShakeRoutine(Ui.Px(amount), duration));
        }

        IEnumerator ShakeRoutine(float amount, float duration)
        {
            float t = 0;
            var basePos = _shakeRoot.anchoredPosition;
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = 1f - t / duration;
                // 取整，避免震动时 UI 落在半像素上产生毛边
                _shakeRoot.anchoredPosition = new Vector2(
                    Mathf.Round(Random.Range(-amount, amount) * k),
                    Mathf.Round(Random.Range(-amount, amount) * k));
                yield return null;
            }
            _shakeRoot.anchoredPosition = basePos;
        }

        // ===== 粒子迸发 =====
        public void Burst(Vector2 anchoredPos, Color color, int count, float speed)
        {
            for (int i = 0; i < count; i++)
            {
                var img = GetParticle();
                img.transform.SetParent(fxLayer, false);
                img.rectTransform.anchoredPosition = anchoredPos;
                img.color = color;
                float s = Random.Range(6f, 12f) * Ui.S;
                img.rectTransform.sizeDelta = new Vector2(s, s);
                img.gameObject.SetActive(true);
                Vector2 dir = Random.insideUnitCircle.normalized;
                float sp = speed * Random.Range(60f, 110f) * Ui.S;
                StartCoroutine(MoveParticle(img, dir * sp, Random.Range(0.35f, 0.7f)));
            }
        }

        IEnumerator MoveParticle(Image img, Vector2 vel, float dur)
        {
            float t = 0;
            var c = img.color;
            while (t < dur)
            {
                t += Time.deltaTime;
                img.rectTransform.anchoredPosition += vel * Time.deltaTime;
                img.color = new Color(c.r, c.g, c.b, 1f - t / dur);
                yield return null;
            }
            img.gameObject.SetActive(false);
        }

        // ===== 伤害飘字 =====
        public void FloatText(Vector2 anchoredPos, string text, Color color, bool big = false)
        {
            var go = new GameObject("floattext", typeof(Text), typeof(Outline));
            go.transform.SetParent(fxLayer, false);
            var t = go.GetComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.text = text;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = color;
            Ui.TagFont(t, big ? 42 : 30);
            t.fontStyle = FontStyle.Bold;
            t.raycastTarget = false;
            var outline = go.GetComponent<Outline>();
            outline.effectColor = new Color(0, 0, 0, 0.85f);
            outline.effectDistance = Ui.V(2, 2);

            var rt = t.rectTransform;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = Ui.V(200, 70);
            StartCoroutine(FloatTextRoutine(rt, big));
        }

        IEnumerator FloatTextRoutine(RectTransform rt, bool big)
        {
            float dur = 0.85f;
            float t = 0;
            // 弹出：0.5 → 1.25 → 1
            float popDur = 0.16f;
            while (t < popDur)
            {
                t += Time.deltaTime;
                float k = t / popDur;
                float s = big ? Mathf.Lerp(0.6f, 1.4f, k) : Mathf.Lerp(0.5f, 1.25f, k);
                rt.localScale = new Vector3(s, s, 1);
                yield return null;
            }
            // 上飘 + 淡出
            var txt = rt.GetComponent<Text>();
            var outline = rt.GetComponent<Outline>();
            var baseCol = txt.color;
            var baseOut = outline.effectColor;
            while (t < dur)
            {
                t += Time.deltaTime;
                rt.anchoredPosition += new Vector2(0, 70f * Ui.S * Time.deltaTime);
                float fade = t > dur * 0.5f ? 1f - (t / dur - 0.5f) * 2f : 1f;
                txt.color = new Color(baseCol.r, baseCol.g, baseCol.b, fade);
                outline.effectColor = new Color(0, 0, 0, 0.85f * fade);
                yield return null;
            }
            Destroy(rt.gameObject);
        }

        // ===== 冲击环（命中瞬间扩散） =====
        public void Impact(Vector2 anchoredPos, Color color, float size)
        {
            var go = new GameObject("impact", typeof(Image));
            go.transform.SetParent(fxLayer, false);
            var img = go.GetComponent<Image>();
            img.sprite = _dot;
            img.raycastTarget = false;
            img.color = new Color(color.r, color.g, color.b, 0.85f);
            var rt = img.rectTransform;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = Ui.V(46, 46);
            StartCoroutine(ImpactRoutine(rt, size));
        }

        IEnumerator ImpactRoutine(RectTransform rt, float size)
        {
            float dur = 0.32f;
            float t = 0;
            var img = rt.GetComponent<Image>();
            var baseCol = img.color;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = t / dur;
                float s = Mathf.Lerp(0.35f, size, k);
                rt.localScale = new Vector3(s, s, 1);
                img.color = new Color(baseCol.r, baseCol.g, baseCol.b, 0.85f * (1f - k));
                yield return null;
            }
            Destroy(rt.gameObject);
        }

        Image GetParticle()
        {
            foreach (var p in _pool)
                if (!p.gameObject.activeSelf) return p;
            var go = new GameObject("particle", typeof(Image));
            var img = go.GetComponent<Image>();
            img.sprite = _dot;
            img.raycastTarget = false;
            go.SetActive(false);
            _pool.Add(img);
            return img;
        }

        static Sprite CreateDotSprite()
        {
            var tex = new Texture2D(8, 8);
            var pixels = new Color[64];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 8f);
        }
    }
}
