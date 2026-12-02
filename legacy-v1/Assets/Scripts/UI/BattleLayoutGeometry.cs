using System.Collections.Generic;
using UnityEngine;

namespace ElementCorridor
{
    // Runtime and the layout template share exactly the same normalized rectangles.
    public static class BattleLayoutGeometry
    {
        public static void Apply(RectTransform player, RectTransform enemies, RectTransform hand, UILayoutPresetData layout)
        {
            if (player != null)
                Set(player, layout.player - new Vector2(0.16f, 0.22f), layout.player + new Vector2(0.16f, 0.21f), Vector2.zero, Vector2.zero);
            if (enemies != null)
                Set(enemies, layout.enemies - new Vector2(0.28f, 0.22f), layout.enemies + new Vector2(0.29f, 0.22f), Vector2.zero, Ui.V(-24f, 0f));
            if (hand != null)
            {
                Vector2 offset = layout.hand - new Vector2(0.5f, 0.13f);
                Set(hand, new Vector2(0.05f, 0f) + offset, new Vector2(0.95f, 0.30f) + offset, Ui.V(0f, -8f), Ui.V(0f, 40f));
            }
        }

        static void Set(RectTransform rect, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }

        public static void PlaceEnemies(RectTransform container, IList<EnemyView> views)
        {
            if (container == null || views == null || views.Count == 0) return;
            int count = views.Count;
            float[] slots = count == 1 ? new[] { 0.68f }
                : count == 2 ? new[] { 0.43f, 0.77f }
                : count == 3 ? new[] { 0.25f, 0.55f, 0.83f }
                : new[] { 0.16f, 0.38f, 0.60f, 0.82f };
            float width = container.rect.width / Mathf.Max(Ui.S, 0.01f);
            float height = container.rect.height / Mathf.Max(Ui.S, 0.01f);
            for (int i = 0; i < count; i++)
            {
                if (views[i] == null) continue;
                float slot = slots[Mathf.Min(i, slots.Length - 1)];
                float depth = count == 1 ? 0.98f : (i % 2 == 0 ? 0.78f : 0.96f);
                float y = Mathf.Lerp(height * 0.57f, height * 0.08f, depth);
                float x = Mathf.Lerp(-width * 0.42f, width * 0.42f, slot);
                views[i].SetBattlePlacement(new Vector2(x, y), Mathf.Lerp(0.70f, 1.02f, depth));
            }
        }
    }
}
