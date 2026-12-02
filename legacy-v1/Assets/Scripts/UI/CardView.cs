// ============================================================
// CardView.cs —— 手牌视图（UGUI）
// 布局：顶部为元素卡面艺术图（元素/名字叠加其上），底部为纯色
// 文本框（类型/描述/AP），保证任何卡面下文字都清晰可读。
// 支持：点击选中再点敌人；或直接拖拽到敌人身上释放。
// ============================================================
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ElementCorridor
{
    public class CardView : MonoBehaviour,
        IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public CardData data;
        public bool available;
        public bool selected;

        GameManager _gm;
        Image _bg;
        Image _art;
        Text _el;
        Text _name;
        Text _type;
        Text _ap;
        Text _desc;
        GameObject _ring;

        public void Init(GameManager gm, CardData card, bool isAvailable, bool detailMode)
        {
            _gm = gm;
            data = card;
            available = isAvailable;
            Build();
            Refresh(detailMode);
        }

        void Build()
        {
            _bg = gameObject.GetComponent<Image>();
            if (_bg == null) _bg = gameObject.AddComponent<Image>();
            _bg.raycastTarget = true;
            _bg.sprite = null;
            _bg.color = new Color(0.07f, 0.08f, 0.12f, 1f);

            var rt = (RectTransform)transform;
            rt.sizeDelta = Ui.V(150, 200);

            // 卡面艺术图（顶部）
            var artGo = new GameObject("art", typeof(Image));
            artGo.transform.SetParent(transform, false);
            _art = artGo.GetComponent<Image>();
            _art.raycastTarget = false;
            _art.preserveAspect = true;
            var artRt = (RectTransform)artGo.transform;
            artRt.anchorMin = new Vector2(0f, 0f); artRt.anchorMax = new Vector2(1f, 0f);
            artRt.pivot = new Vector2(0.5f, 0f);
            artRt.anchoredPosition = Ui.V(0f, 76f);
            artRt.sizeDelta = new Vector2(Ui.Px(-4f), Ui.Px(120f));

            // 艺术图顶部标题遮罩（让元素/名字可读）
            var tsh = new GameObject("titleshade", typeof(Image));
            tsh.transform.SetParent(transform, false);
            var tshImg = tsh.GetComponent<Image>();
            tshImg.color = new Color(0.02f, 0.03f, 0.07f, 0.72f);
            tshImg.raycastTarget = false;
            var tshRt = (RectTransform)tsh.transform;
            tshRt.anchorMin = new Vector2(0f, 0f); tshRt.anchorMax = new Vector2(1f, 0f);
            tshRt.pivot = new Vector2(0.5f, 0f);
            tshRt.anchoredPosition = Ui.V(0f, 146f);
            tshRt.sizeDelta = new Vector2(0f, Ui.Px(50f));

            // 底部纯色文本框（不透明，保证文字清晰）
            var tb = new GameObject("textbox", typeof(Image));
            tb.transform.SetParent(transform, false);
            var tbImg = tb.GetComponent<Image>();
            tbImg.color = new Color(0.05f, 0.06f, 0.1f, 1f);
            tbImg.raycastTarget = false;
            var tbRt = (RectTransform)tb.transform;
            tbRt.anchorMin = new Vector2(0f, 0f); tbRt.anchorMax = new Vector2(1f, 0f);
            tbRt.pivot = new Vector2(0.5f, 0f);
            tbRt.anchoredPosition = Vector2.zero;
            tbRt.sizeDelta = new Vector2(0f, Ui.Px(76f));

            _el = MakeText("el", Ui.V(8, 174), Ui.V(-8, -4), TextAnchor.UpperLeft, 22);
            _el.fontStyle = FontStyle.Bold;
            _name = MakeText("name", Ui.V(8, 154), Ui.V(-8, -24), TextAnchor.UpperLeft, 14);
            _name.fontStyle = FontStyle.Bold;
            _type = MakeText("type", Ui.V(8, 58), Ui.V(-8, -126), TextAnchor.UpperLeft, 11);
            _desc = MakeText("desc", Ui.V(8, 22), Ui.V(-8, -142), TextAnchor.UpperLeft, 11);
            // 描述长短不一：自动缩放以完整放进文本框，避免溢出卡面
            _desc.resizeTextForBestFit = true;
            _desc.resizeTextMinSize = 7;
            _desc.resizeTextMaxSize = Ui.Font(11);
            _ap = MakeText("ap", Ui.V(8, 3), Ui.V(-8, -179), TextAnchor.LowerLeft, 13);
            _ap.fontStyle = FontStyle.Bold;

            // 选中环
            _ring = new GameObject("ring", typeof(Image));
            _ring.transform.SetParent(transform, false);
            var rimg = _ring.GetComponent<Image>();
            rimg.color = new Color(0.96f, 0.78f, 0.42f, 0.9f);
            rimg.raycastTarget = false;
            var rrt = (RectTransform)_ring.transform;
            rrt.anchorMin = Vector2.zero; rrt.anchorMax = Vector2.one;
            rrt.offsetMin = Ui.V(-3, -3); rrt.offsetMax = Ui.V(3, 3);
            rrt.pivot = new Vector2(0.5f, 0.5f);
            _ring.SetActive(false);
        }

        Text MakeText(string n, Vector2 min, Vector2 max, TextAnchor anchor, int size)
        {
            var go = new GameObject(n, typeof(Text));
            go.transform.SetParent(transform, false);
            var t = go.GetComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.alignment = anchor;
            Ui.TagFont(t, size);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = min; rt.offsetMax = max;
            return t;
        }

        public void Refresh(bool detailMode)
        {
            var c = ElementMeta.GetColor(data.element);
            var frame = _gm != null && _gm.database != null ? _gm.database.GetFrame(data.element) : null;
            if (frame != null)
            {
                _art.sprite = frame;
                _art.color = Color.white;
            }
            else
            {
                _art.sprite = null;
                _art.color = new Color(0.12f, 0.14f, 0.2f, 1f);
            }
            _el.color = c;
            _el.text = data.element == ElementType.None ? "·" : ElementMeta.GetName(data.element);
            _name.text = data.cardName;
            _name.color = Color.white;
            _type.text = TypeName(data.cardType);
            _type.color = new Color(0.62f, 0.69f, 0.79f);
            _desc.text = detailMode ? (string.IsNullOrEmpty(data.detail) ? data.desc : data.detail) : data.desc;
            _desc.color = new Color(0.78f, 0.84f, 0.92f);
            _ap.text = "AP " + data.ap;
            _ap.color = available ? new Color(0.36f, 0.83f, 0.6f) : new Color(1f, 0.48f, 0.48f);
            _ring.SetActive(selected);
            var grp = gameObject.GetComponent<Outline>();
            if (grp == null) grp = gameObject.AddComponent<Outline>();
            grp.effectColor = new Color(c.r, c.g, c.b, available ? 0.8f : 0.35f);
            grp.effectDistance = Ui.V(2, 2);
            var grp2 = gameObject.GetComponent<CanvasGroup>();
            if (grp2 == null) grp2 = gameObject.AddComponent<CanvasGroup>();
            grp2.alpha = available ? 1f : 0.5f;
        }

        public void SetSelected(bool s)
        {
            selected = s;
            _ring.SetActive(s);
        }

        static string TypeName(CardType t)
        {
            switch (t)
            {
                case CardType.Attack: return "攻击";
                case CardType.Defense: return "防御";
                case CardType.Special: return "特殊";
                case CardType.Recover: return "回复";
                default: return "";
            }
        }

        // ===== 点击：选中 / 取消 =====
        public void OnPointerClick(PointerEventData e)
        {
            if (!available || e.button != PointerEventData.InputButton.Left) return;
            _gm.OnCardClick(this);
        }

        // ===== 拖拽 =====
        public void OnBeginDrag(PointerEventData e)
        {
            if (!available) return;
            _gm.OnCardDragBegin(this);
        }

        public void OnDrag(PointerEventData e)
        {
            if (!available) return;
            _gm.OnCardDragMove(this, e);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!available) return;
            _gm.OnCardDragEnd(this, e);
        }
    }
}
