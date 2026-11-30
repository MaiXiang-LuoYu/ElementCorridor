// ============================================================
// ElementMeta.cs —— 元素元数据，对应 RULES.elementMeta
// 固定设计常量，用静态映射；颜色用于 UI 与特效。
// ============================================================
using UnityEngine;

namespace ElementCorridor
{
    public static class ElementMeta
    {
        public static string GetName(ElementType el)
        {
            switch (el)
            {
                case ElementType.Fire: return "火";
                case ElementType.Ice: return "冰";
                case ElementType.Poison: return "毒";
                case ElementType.Thunder: return "雷";
                case ElementType.Wind: return "风";
                case ElementType.Light: return "光";
                default: return "";
            }
        }

        public static string GetMarkName(ElementType el)
        {
            switch (el)
            {
                case ElementType.Fire: return "灼烧";
                case ElementType.Ice: return "冻结";
                case ElementType.Poison: return "中毒";
                case ElementType.Thunder: return "感电";
                case ElementType.Wind: return "牵引";
                case ElementType.Light: return "护佑";
                default: return "";
            }
        }

        public static Color GetColor(ElementType el)
        {
            switch (el)
            {
                case ElementType.Fire: return Hex("FF8A5C");
                case ElementType.Ice: return Hex("6CC7FF");
                case ElementType.Poison: return Hex("9BE86B");
                case ElementType.Thunder: return Hex("FFD54F");
                case ElementType.Wind: return Hex("9AD6FF");
                case ElementType.Light: return Hex("FFE9A8");
                default: return Color.gray;
            }
        }

        // 印记每回合固定伤害：火 5、毒每层 4
        public const int FireMarkDmg = 5;
        public const int PoisonMarkDmgPerStack = 4;
        public const int MaxPoisonStacks = 5;
        public const int MarkDurationTurns = 3;

        static Color Hex(string html)
        {
            ColorUtility.TryParseHtmlString("#" + html, out var c);
            return c;
        }
    }
}
