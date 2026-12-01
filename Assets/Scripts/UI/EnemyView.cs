// ============================================================
// EnemyView.cs —— 敌人视图（UGUI），对应敌人实体 + 行动预告
// 透明3D小模型，点击选中为目标；下方保留原状态与行动预告。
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
        BattleActorModel _model;
        Text _name;
        Text _tag;
        Image _hpFill;
        Text _hpText;
        Text _intent;
        Text _marks;
        bool _dead;
        float _battleScale = 1f;
        float _userScale = 1f;

        public void Init(GameManager gm, EnemyState e, EnemyData d)
        {
            _gm = gm;
            state = e;
            data = d;
            Build();
            Refresh();
        }

        public void PlayHit()
        {
            if (_model != null) _model.PlayHit();
        }

        public void PlayCast()
        {
            if (_model != null) _model.PlayCast();
        }

        void Build()
        {
            var rt = (RectTransform)transform;
            rt.sizeDelta = Ui.V(190, 260);

            var bg = gameObject.GetComponent<Image>();
            if (bg == null) bg = gameObject.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.11f, 0.18f, 0f);
            bg.raycastTarget = true;

            _intent = TopText("intent", -10, 164, 18, 12, TextAnchor.MiddleCenter);
            _intent.color = new Color(1f, 0.48f, 0.48f);
            _intent.fontStyle = FontStyle.Bold;

            // Compact health bar sits just above the creature's head.
            var hbar = new GameObject("hpbar", typeof(Image));
            hbar.transform.SetParent(transform, false);
            var hb = hbar.GetComponent<Image>();
            hb.color = new Color(0.12f, 0.14f, 0.2f, 0.95f);
            hb.raycastTarget = false;
            var hbrt = (RectTransform)hbar.transform;
            hbrt.anchorMin = new Vector2(0.5f, 1f); hbrt.anchorMax = new Vector2(0.5f, 1f);
            hbrt.pivot = new Vector2(0.5f, 1f);
            hbrt.anchoredPosition = Ui.V(0, -32);
            hbrt.sizeDelta = Ui.V(86, 8);

            EnemyRole role = state.isBoss ? EnemyRole.Boss : state.elite ? EnemyRole.Elite : state.role;
            _model = BattleActorModel.Create(rt, false, state.faction, role);
            var prt = (RectTransform)_model.transform;
            prt.anchorMin = new Vector2(0.5f, 1f); prt.anchorMax = new Vector2(0.5f, 1f);
            prt.pivot = new Vector2(0.5f, 1f);
            prt.anchoredPosition = Ui.V(0, -44);
            prt.sizeDelta = Ui.V(148, 146);

            // Identity and status stay below the model, separated from the overhead health bar.
            _name = TopText("name", -192, 174, 17, 13, TextAnchor.MiddleCenter);
            _name.fontStyle = FontStyle.Bold;
            _tag = TopText("tag", -210, 174, 13, 9, TextAnchor.MiddleCenter);
            _tag.fontStyle = FontStyle.Bold;
            _marks = TopText("marks", -225, 178, 16, 10, TextAnchor.MiddleCenter);

            var fgo = new GameObject("fill", typeof(Image));
            fgo.transform.SetParent(hbar.transform, false);
            _hpFill = fgo.GetComponent<Image>();
            _hpFill.color = new Color(0.36f, 0.83f, 0.6f);
            _hpFill.raycastTarget = false;
            var frt = (RectTransform)fgo.transform;
            frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
            frt.offsetMin = Vector2.zero; frt.offsetMax = Vector2.zero;
            frt.pivot = new Vector2(0f, 0.5f);

            _hpText = TopText("hptext", -20, 90, 12, 9, TextAnchor.MiddleCenter);
            _hpText.color = Color.white;

            ApplyScale(Ui.EnemyScale);
        }

        public void SetBattlePlacement(Vector2 anchoredPosition, float depthScale)
        {
            var rt = (RectTransform)transform;
            rt.anchoredPosition = Ui.V(anchoredPosition);
            _battleScale = Mathf.Clamp(depthScale, 0.62f, 1.08f);
            ApplyCombinedScale();
        }

        public void ApplyScale(float scale)
        {
            _userScale = Mathf.Clamp(scale, 0.8f, 1.15f);
            ApplyCombinedScale();
        }

        void ApplyCombinedScale()
        {
            transform.localScale = Vector3.one * (_battleScale * _userScale);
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
            if (_model != null) _model.SetFrozen(state.stunned > 0);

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
            if (_model != null) _model.SetSelected(s);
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

        public void ShowDead()
        {
            if (_dead) return;
            _dead = true;
            var cg = GetComponent<CanvasGroup>();
            if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0.22f;
            cg.blocksRaycasts = false;
            if (_intent != null) _intent.text = "";
            if (_model != null) _model.SetVisible(false);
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
