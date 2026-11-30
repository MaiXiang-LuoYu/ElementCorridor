using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ElementCorridor
{
    // A non-blocking shade keeps the existing palette and layout intact.
    [DisallowMultipleComponent]
    public class UiInteractionFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler, IPointerClickHandler, ISubmitHandler
    {
        Selectable _control;
        Image _shade;
        bool _hovered, _pressed;

        void Awake()
        {
            _control = GetComponent<Selectable>();
            if (_control == null) return;
            var colors = _control.colors;
            colors.highlightedColor = colors.normalColor;
            colors.pressedColor = colors.normalColor;
            colors.selectedColor = colors.normalColor;
            _control.colors = colors;
        }

        void Start()
        {
            var go = new GameObject("InteractionShade", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            _shade = go.GetComponent<Image>();
            _shade.raycastTarget = false;
            _shade.color = Color.clear;
            var layout = go.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;
        }

        bool CanInteract => _control != null && _control.IsActive() && _control.IsInteractable();

        void Update()
        {
            if (_shade == null) return;
            float target = CanInteract ? (_pressed ? 0.24f : _hovered ? 0.13f : 0f) : 0f;
            float alpha = Mathf.MoveTowards(_shade.color.a, target, Time.unscaledDeltaTime * 2.5f);
            _shade.color = new Color(0, 0, 0, alpha);
        }

        void OnDisable()
        {
            _hovered = _pressed = false;
            if (_shade != null) _shade.color = Color.clear;
        }

        public void OnPointerEnter(PointerEventData e) { _hovered = true; }
        public void OnPointerExit(PointerEventData e) { _hovered = _pressed = false; }
        public void OnPointerDown(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left && CanInteract) _pressed = true;
        }
        public void OnPointerUp(PointerEventData e) { _pressed = false; }
        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left && CanInteract && SfxManager.I != null)
                SfxManager.I.Click();
        }
        public void OnSubmit(BaseEventData e)
        {
            if (CanInteract && SfxManager.I != null) SfxManager.I.Click();
        }
    }
}
