// ============================================================
// PlayerView.cs —— 玩家实体视图（UGUI）
// 实体下方两条能量条：生命（红）、行动点（绿）；护盾数字。
// ============================================================
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ElementCorridor
{
    public class PlayerView : MonoBehaviour
    {
        Image _portrait;
        Image _hpFill;
        Image _apFill;
        Text _hpText;
        Text _apText;
        Text _shield;

        public void Init(PlayerState p)
        {
            Build();
            Refresh(p);
        }

        // 受击动画：立绘闪白 + 抖动
        public void PlayHit()
        {
            StartCoroutine(HitRoutine());
        }

        IEnumerator HitRoutine()
        {
            if (_portrait == null) yield break;
            var baseCol = _portrait.color;
            var baseScale = _portrait.transform.localScale;
            _portrait.color = Color.white;
            _portrait.transform.localScale = baseScale * 1.12f;
            yield return new WaitForSeconds(0.06f);
            _portrait.color = baseCol;
            _portrait.transform.localScale = baseScale * 0.94f;
            yield return new WaitForSeconds(0.05f);
            _portrait.transform.localScale = baseScale;
        }

        // 施法动画：立绘快速脉冲
        public void PlayCast()
        {
            StartCoroutine(CastRoutine());
        }

        IEnumerator CastRoutine()
        {
            if (_portrait == null) yield break;
            var baseScale = _portrait.transform.localScale;
            _portrait.transform.localScale = baseScale * 1.1f;
            yield return new WaitForSeconds(0.08f);
            _portrait.transform.localScale = baseScale;
        }

        void Build()
        {
            var rt = (RectTransform)transform;
            rt.sizeDelta = Ui.V(240, 200);

            // 立绘
            var pgo = new GameObject("portrait", typeof(Image));
            pgo.transform.SetParent(transform, false);
            _portrait = pgo.GetComponent<Image>();
            _portrait.raycastTarget = false;
            _portrait.color = new Color(0.35f, 0.6f, 0.85f);
            var prt = (RectTransform)pgo.transform;
            prt.anchorMin = new Vector2(0.5f, 1f); prt.anchorMax = new Vector2(0.5f, 1f);
            prt.pivot = new Vector2(0.5f, 1f);
            prt.anchoredPosition = Ui.V(0, -10);
            prt.sizeDelta = Ui.V(110, 110);

            // 血条
            MakeBar("hp", -126, new Color(0.85f, 0.3f, 0.3f), out _hpFill);
            _hpText = MakeText("hptext", -126, 16);

            // AP 条
            MakeBar("ap", -150, new Color(0.36f, 0.83f, 0.6f), out _apFill);
            _apText = MakeText("aptext", -150, 16);

            // 护盾
            _shield = MakeText("shield", -174, 18);
            _shield.color = new Color(0.6f, 0.78f, 1f);
            ApplyScale(Ui.PlayerScale);
        }

        public void ApplyScale(float scale)
        {
            transform.localScale = Vector3.one * Mathf.Clamp(scale, 0.8f, 1.2f);
        }

        void MakeBar(string n, int y, Color col, out Image fill)
        {
            var bg = new GameObject(n, typeof(Image));
            bg.transform.SetParent(transform, false);
            bg.GetComponent<Image>().color = new Color(0.12f, 0.14f, 0.2f, 1f);
            var brt = (RectTransform)bg.transform;
            brt.anchorMin = new Vector2(0.5f, 1f); brt.anchorMax = new Vector2(0.5f, 1f);
            brt.pivot = new Vector2(0.5f, 1f);
            brt.anchoredPosition = Ui.V(0, y);
            brt.sizeDelta = Ui.V(220, 18);

            var fgo = new GameObject("fill", typeof(Image));
            fgo.transform.SetParent(bg.transform, false);
            fill = fgo.GetComponent<Image>();
            fill.color = col;
            fill.raycastTarget = false;
            var frt = (RectTransform)fgo.transform;
            frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
            frt.offsetMin = Vector2.zero; frt.offsetMax = Vector2.zero;
            frt.pivot = new Vector2(0f, 0.5f);
        }

        Text MakeText(string n, int y, int h)
        {
            var go = new GameObject(n, typeof(Text));
            go.transform.SetParent(transform, false);
            var t = go.GetComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.alignment = TextAnchor.MiddleCenter;
            Ui.TagFont(t, 12);
            t.fontStyle = FontStyle.Bold;
            t.raycastTarget = false;
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = Ui.V(0, y);
            rt.sizeDelta = Ui.V(220, h);
            return t;
        }

        public void SetPortrait(Sprite s)
        {
            if (_portrait != null && s != null)
            {
                _portrait.sprite = s;
                _portrait.color = Color.white;
                _portrait.preserveAspect = true;
            }
        }

        public void Refresh(PlayerState p)
        {
            _hpFill.transform.localScale = new Vector3((float)p.hp / p.maxHp, 1f, 1f);
            _hpText.text = "生命 " + p.hp + "/" + p.maxHp;
            _apFill.transform.localScale = new Vector3((float)p.ap / p.maxAp, 1f, 1f);
            _apText.text = "行动点 " + p.ap + "/" + p.maxAp;
            _shield.text = p.shield > 0 ? "护盾 " + p.shield : "";
        }
    }
}
