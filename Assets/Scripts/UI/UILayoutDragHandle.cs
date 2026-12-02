using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ElementCorridor
{
    // This is the only interactive layer above the sample battle visuals.
    [DisallowMultipleComponent]
    public sealed class UILayoutDragHandle : MonoBehaviour, IBeginDragHandler, IDragHandler,
        IEndDragHandler, IInitializePotentialDragHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public int Slot { get; private set; }
        BattleLayoutEditor _editor;
        RectTransform _parent;
        Image _image;
        Color _color;
        Vector2 _previous;
        int _pointerId;
        bool _dragging;

        public void Init(BattleLayoutEditor editor, int slot, Color color)
        {
            _editor = editor;
            Slot = slot;
            _parent = transform.parent as RectTransform;
            _image = GetComponent<Image>();
            _color = color;
            Tint(false);
        }

        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            eventData.useDragThreshold = false;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || _editor == null || _parent == null) return;
            _dragging = RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _parent, eventData.position, eventData.pressEventCamera, out _previous);
            _pointerId = eventData.pointerId;
            if (_dragging) Tint(true);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_dragging || eventData.pointerId != _pointerId || _editor == null || _parent == null) return;
            Vector2 current;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _parent, eventData.position, eventData.pressEventCamera, out current)) return;
            var viewport = _editor.PreviewRoot;
            if (viewport == null || viewport.rect.width <= 0f || viewport.rect.height <= 0f) return;
            Vector2 delta = current - _previous;
            _previous = current;
            _editor.Move(Slot, new Vector2(delta.x / viewport.rect.width, delta.y / viewport.rect.height));
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId) return;
            _dragging = false;
            Tint(false);
        }

        public void OnPointerEnter(PointerEventData eventData) { Tint(true); }
        public void OnPointerExit(PointerEventData eventData) { if (!_dragging) Tint(false); }
        void OnDisable() { _dragging = false; Tint(false); }

        void Tint(bool highlighted)
        {
            if (_image != null) _image.color = new Color(_color.r, _color.g, _color.b, highlighted ? 0.16f : 0.045f);
        }
    }
}
