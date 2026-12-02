// ============================================================
// CardData.cs —— 卡牌数据（ScriptableObject），对应 RULES.cards
// 在 Project 窗口右键 Create > 元素回廊 > 卡牌 即可创建。
// ============================================================
using UnityEngine;

namespace ElementCorridor
{
    [CreateAssetMenu(fileName = "Card", menuName = "元素回廊/卡牌", order = 1)]
    public class CardData : ScriptableObject
    {
        [Header("基础信息")]
        public string cardName;
        public ElementType element = ElementType.None;
        public CardType cardType = CardType.Attack;
        public int ap = 1;                 // 行动点消耗
        public int cost;                   // 商店价格（余烬）

        [Header("伤害")]
        public int damage;                 // 基础伤害
        public bool fullAoe;               // true = 对全体敌人生效
        public int extraTargets;           // >0 = 额外作用 N 个敌人（随机/相邻）

        [Header("印记 / 元素")]
        public ElementType mark = ElementType.None;  // 施加的印记元素
        public int poisonStacks;           // 额外施加中毒层数
        public bool trigger;               // 引爆印记，触发元素联动

        [Header("防御 / 回复")]
        public int shield;                 // 获得护盾
        public int heal;                   // 回复生命

        [Header("描述")]
        [TextArea(2, 4)] public string desc;       // 简介
        [TextArea(3, 6)] public string detail;     // 详细介绍

        /// <summary>是否需要选择目标（防御/回复无需目标）。</summary>
        public bool NeedsTarget()
        {
            return cardType != CardType.Defense && cardType != CardType.Recover;
        }
    }
}
