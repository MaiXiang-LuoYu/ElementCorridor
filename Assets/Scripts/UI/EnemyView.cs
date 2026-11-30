// ============================================================
// EnemyView.cs —— 敌人视图（UGUI），对应敌人实体 + 行动预告
// 立绘可用 EnemyData.sprite；无则用色块占位。点击选中为目标。
// ============================================================
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ElementCorridor
{
    public class EnemyView : MonoBehaviour, IPointerClickHandler
    {
        public EnemyState state;
        public EnemyData data;

        GameManager _gm;
        Image _portrait;
        Text _name;
        Text _tag;
        Image _hpFill;
        Text _hpText;
        Text _intent;
        Text _marks;
        GameObject _sel;
        bool _dead;

        public void Init(GameManager gm, EnemyState e, EnemyData d)
        {
            _gm = gm;
            state = e;
            data = d;
            Build();
            Refresh();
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

        // 施法/前冲动画
        public void PlayCast()
        {
            StartCoroutine(CastRoutine());
        }

        IEnumerator CastRoutine()
        {
            if (_portrait == null) yield break;
            var baseScale = _portrait.transform.localScale;
            _portrait.transform.localScale = baseScale * 1.08f;
            yield return new WaitForSeconds(0.08f);
            _portrait.transform.localScale = baseScale;
        }

        void Build()
        {
            var rt = (RectTransform)transform;
            rt.sizeDelta = Ui.V(180, 240);

            var bg = gameObject.GetComponent<Image>();
            if (bg == null) bg = gameObject.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.11f, 0.18f, 0.35f);
            bg.raycastTarget = true;

            _intent = TopText("intent", -10, 160, 20, 13, TextAnchor.MiddleCenter);
            _intent.color = new Color(1f, 0.48f, 0.48f);
            _intent.fontStyle = FontStyle.Bold;

            // 立绘
            var pgo = new GameObject("portrait", typeof(Image));
            pgo.transform.SetParent(transform, false);
            _portrait = pgo.GetComponent<Image>();
            _portrait.raycastTarget = false;
            var prt = (RectTransform)pgo.transform;
            prt.anchorMin = new Vector2(0.5f, 1f); prt.anchorMax = new Vector2(0.5f, 1f);
            prt.pivot = new Vector2(0.5f, 1f);
            prt.anchoredPosition = Ui.V(0, -32);
            prt.sizeDelta = Ui.V(118, 118);

            _name = TopText("name", -152, 160, 18, 14, TextAnchor.MiddleCenter);
            _name.fontStyle = FontStyle.Bold;
            _tag = TopText("tag", -170, 160, 14, 10, TextAnchor.MiddleCenter);
            _tag.fontStyle = FontStyle.Bold;
            _marks = TopText("marks", -186, 160, 16, 11, TextAnchor.MiddleCenter);

            // 血条
            var hbar = new GameObject("hpbar", typeof(Image));
            hbar.transform.SetParent(transform, false);
            var hb = hbar.GetComponent<Image>();
            hb.color = new Color(0.12f, 0.14f, 0.2f, 1f);
            hb.raycastTarget = false;
            var hbrt = (RectTransform)hbar.transform;
            hbrt.anchorMin = new Vector2(0.5f, 1f); hbrt.anchorMax = new Vector2(0.5f, 1f);
            hbrt.pivot = new Vector2(0.5f, 1f);
            hbrt.anchoredPosition = Ui.V(0, -208);
            hbrt.sizeDelta = Ui.V(160, 16);

            var fgo = new GameObject("fill", typeof(Image));
            fgo.transform.SetParent(hbar.transform, false);
            _hpFill = fgo.GetComponent<Image>();
            _hpFill.color = new Color(0.36f, 0.83f, 0.6f);
            _hpFill.raycastTarget = false;
            var frt = (RectTransform)fgo.transform;
            frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
            frt.offsetMin = Vector2.zero; frt.offsetMax = Vector2.zero;
            frt.pivot = new Vector2(0f, 0.5f);

            _hpText = TopText("hptext", -208, 160, 16, 10, TextAnchor.MiddleCenter);
            _hpText.color = Color.white;

            // 选中框
            _sel = new GameObject("sel", typeof(Image));
            _sel.transform.SetParent(transform, false);
            var si = _sel.GetComponent<Image>();
            // Outline draws around an invisible center instead of covering the portrait.
            si.color = Color.clear;
            si.raycastTarget = false;
            var outline = _sel.AddComponent<Outline>();
            outline.effectColor = new Color(0.96f, 0.78f, 0.42f, 0.85f);
            outline.effectDistance = Ui.V(2, -2);
            outline.useGraphicAlpha = false;
            var srt = (RectTransform)_sel.transform;
            srt.anchorMin = Vector2.zero; srt.anchorMax = Vector2.one;
            srt.offsetMin = Ui.V(-3, -3); srt.offsetMax = Ui.V(3, 3);
            _sel.SetActive(false);
            ApplyScale(Ui.EnemyScale);
        }

        public void ApplyScale(float scale)
        {
            transform.localScale = Vector3.one * Mathf.Clamp(scale, 0.8f, 1.15f);
        }

        Text TopText(string n, int y, int w, int h, int size, TextAnchor anchor)
        {
            var go = new GameObject(n, typeof(Text));
            go.transform.SetParent(transform, false);
            var t = go.GetComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.alignment = anchor;
            Ui.TagFont(t, size);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = Ui.V(0, y);
            rt.sizeDelta = Ui.V(w, h);
            return t;
        }

        public void Refresh()
        {
            if (_dead) return;
            // 立绘
            if (data != null && data.sprite != null)
            {
                _portrait.sprite = data.sprite;
                _portrait.color = state.stunned > 0 ? new Color(0.55f, 0.82f, 1f) : Color.white;
            }
            else
            {
                _portrait.sprite = null;
                _portrait.color = state.stunned > 0 ? new Color(0.45f, 0.72f, 0.95f) : PortraitColor();
            }

            _name.text = state.name;
            _name.color = Color.white;
            if (_tag != null)
            {
                string tag = EnemyMeta.Tag(state);
                if (state.isBoss && state.phase2) tag += " · 二阶段";
                _tag.text = tag;
                _tag.color = EnemyMeta.FactionColor(state.faction);
            }

            float ratio = (float)state.hp / state.maxHp;
            _hpFill.fillCenter = true;
            _hpFill.transform.localScale = new Vector3(Mathf.Clamp01(ratio), 1f, 1f);
            _hpText.text = state.hp + "/" + state.maxHp;

            _intent.text = IntentText();
            _marks.text = MarksText();
        }

        public void SetSelected(bool s)
        {
            _sel.SetActive(s);
        }

        string IntentText()
        {
            if (state.stunned > 0) return "冻结";
            bool willSpecial = state.specialTimer + 1 >= state.specialInterval
                               && state.specialIntent != IntentType.Attack;
            if (willSpecial)
            {
                switch (state.specialIntent)
                {
                    case IntentType.MultiStrike:
                        return "连击 x" + Mathf.Max(1, state.specialValue);
                    case IntentType.Heal:
                        return "治疗 " + state.specialValue;
                    case IntentType.Charge:
                        int cd = Mathf.RoundToInt(state.atk * (state.specialMultPct / 100f));
                        return (state.isBoss ? "湮灭波 " : "重击 ") + cd;
                    case IntentType.Fortify:
                        return "护甲 +" + state.specialValue;
                    case IntentType.Buff:
                        return "强化 +" + state.specialValue;
                }
            }
            return "攻击 " + state.atk;
        }

        string MarksText()
        {
            var sb = new StringBuilder();
            foreach (var kv in state.marks)
            {
                if (kv.Value.turns > 0)
                {
                    if (sb.Length > 0) sb.Append("  ");
                    sb.Append(ElementMeta.GetMarkName(kv.Key));
                    if (kv.Key == ElementType.Poison) sb.Append(kv.Value.stacks);
                }
            }
            return sb.ToString();
        }

        Color PortraitColor()
        {
            Color c = EnemyMeta.FactionColor(state.faction);
            if (state.isBoss) return Color.Lerp(c, Color.white, 0.25f);
            if (state.elite) return Color.Lerp(c, Color.black, 0.2f);
            return Color.Lerp(c, Color.black, 0.35f);
        }

        public void ShowDead()
        {
            if (_dead) return;
            _dead = true;
            var cg = GetComponent<CanvasGroup>();
            if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0.22f;
            cg.blocksRaycasts = false;
            if (_intent != null) _intent.text = "";
            if (_sel != null) _sel.SetActive(false);
            StartCoroutine(DeadRoutine(cg));
        }

        IEnumerator DeadRoutine(CanvasGroup cg)
        {
            float t = 0f;
            while (t < 0.35f)
            {
                t += Time.deltaTime;
                cg.alpha = Mathf.Lerp(0.22f, 0f, t / 0.35f);
                yield return null;
            }
            gameObject.SetActive(false);
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left && state.IsAlive()) _gm.OnEnemyClick(this);
        }
    }
}
