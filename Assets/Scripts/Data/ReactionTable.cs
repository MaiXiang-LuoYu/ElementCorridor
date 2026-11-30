// ============================================================
// ReactionTable.cs —— 元素联动，对应 RULES.reactions
// 印记源（火/冰/毒）+ 引爆源（雷/风）组合出 6 种反应。
// ============================================================
namespace ElementCorridor
{
    /// <summary>一次元素联动的静态数据。</summary>
    public class ReactionInfo
    {
        public string name;
        public int damage;                // 固定伤害（0 表示无）
        public int perStack;              // 每层伤害（毒，0 表示无）
        public bool aoe;                  // 是否范围
        public int freeze;                // 冻结回合数
        public float armorPct;            // 破防百分比
        public ElementType spread;        // 扩散元素（None=不扩散）
        public int markDmg;               // 印记增强后的每回合伤害
        public float markDmgMult = 1f;    // 印记伤害倍率
    }

    public static class ReactionTable
    {
        /// <summary>根据印记元素与引爆元素查找联动；不存在返回 null。</summary>
        public static ReactionInfo Find(ElementType mark, ElementType trigger)
        {
            if (mark == ElementType.Fire && trigger == ElementType.Thunder)
                return new ReactionInfo { name = "过载", damage = 30, aoe = true };

            if (mark == ElementType.Ice && trigger == ElementType.Thunder)
                return new ReactionInfo { name = "超导", damage = 16, freeze = 1, armorPct = 0.3f };

            if (mark == ElementType.Poison && trigger == ElementType.Thunder)
                return new ReactionInfo { name = "电解", perStack = 6 };

            if (mark == ElementType.Fire && trigger == ElementType.Wind)
                return new ReactionInfo { name = "焚风", spread = ElementType.Fire, markDmg = 6 };

            if (mark == ElementType.Ice && trigger == ElementType.Wind)
                return new ReactionInfo { name = "霜暴", freeze = 1, aoe = true, damage = 10 };

            if (mark == ElementType.Poison && trigger == ElementType.Wind)
                return new ReactionInfo { name = "瘴风", spread = ElementType.Poison, markDmgMult = 1.5f };

            return null;
        }
    }
}
