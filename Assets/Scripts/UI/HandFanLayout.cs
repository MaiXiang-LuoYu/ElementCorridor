using System.Collections.Generic;
using UnityEngine;

namespace ElementCorridor
{
    public class HandFanLayout : MonoBehaviour
    {
        readonly List<RectTransform> _cards = new List<RectTransform>();
        readonly List<Vector2> _positions = new List<Vector2>();
        readonly List<float> _angles = new List<float>();
        RectTransform _rect;
        void Awake()
        {
            _rect = transform as RectTransform;
        }

        public void SetCards(IList<CardView> cards, CardView focused)
        {
            _cards.Clear();
            for (int i = 0; i < cards.Count; i++)
            {
                if (cards[i] == null) continue;
                var card = cards[i].transform as RectTransform;
                if (card == null || card.parent != transform) continue;
                _cards.Add(card);
            }

            _positions.Clear();
            _angles.Clear();
            int count = _cards.Count;
            if (count == 0) return;

            float cardWidth = Ui.Px(150f) * UILayoutSettings.Active.handScale;
            float step = count <= 1 ? 0f : Mathf.Min(Ui.Px(82f), (_rect.rect.width - cardWidth) / (count - 1));
            step = Mathf.Max(Ui.Px(38f), step);
            float total = step * (count - 1);
            float centerY = Ui.Px(105f);
            float lift = Ui.Px(45f);
            float spread = Ui.Px(30f);
            int focusIndex = focused != null ? _cards.IndexOf(focused.transform as RectTransform) : -1;

            for (int i = 0; i < count; i++)
            {
                float normalized = count == 1 ? 0f : (i / (float)(count - 1) - 0.5f) * 2f;
                float offsetX = i * step - total * 0.5f;
                float y = centerY + Ui.Px(42f) * (1f - normalized * normalized);
                float angle = -normalized * 8f;
                if (focusIndex >= 0 && i != focusIndex)
                {
                    float distance = i - focusIndex;
                    float direction = Mathf.Sign(distance);
                    float amount = Mathf.Clamp01(1f - (Mathf.Abs(distance) - 1f) / 2.5f);
                    offsetX += direction * spread * amount;
                    y -= lift * amount;
                }
                else if (i == focusIndex)
                {
                    y += lift;
                }
                _positions.Add(new Vector2(offsetX, y));
                _angles.Add(angle);
                _cards[i].SetSiblingIndex(i);
                _cards[i].localScale = Vector3.one * UILayoutSettings.Active.handScale;
            }
            if (focusIndex >= 0) _cards[focusIndex].SetAsLastSibling();
        }

        void LateUpdate()
        {
            float blend = 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime);
            for (int i = 0; i < _cards.Count && i < _positions.Count; i++)
            {
                var card = _cards[i];
                if (card == null || card.parent != transform) continue;
                Vector2 target = _positions[i];
                float angle = _angles[i];
                card.anchoredPosition = Vector2.Lerp(card.anchoredPosition, target, blend);
                card.localRotation = Quaternion.Lerp(card.localRotation, Quaternion.Euler(0f, 0f, angle), blend);
            }
        }
    }
}
