// ============================================================
// EnemyData.cs —— 敌人数据（ScriptableObject），对应 RULES.enemyBase
// ============================================================
using UnityEngine;

namespace ElementCorridor
{
    [CreateAssetMenu(fileName = "Enemy", menuName = "元素回廊/敌人", order = 2)]
    public class EnemyData : ScriptableObject
    {
        [Header("基础")]
        public string enemyName;
        public EnemyFaction faction = EnemyFaction.Fire;
        public EnemyRole role = EnemyRole.Minion;
        public int hp = 60;
        public int attack = 12;
        public int defense;
        public int armor;
        public IntentType intent = IntentType.Attack;

        [Header("阵营被动")]
        public EnemyPassive passive = EnemyPassive.None;
        public int passiveValue;
        [TextArea] public string mechanic;

        [Header("Boss 阶段（0 = 不启用）")]
        public int phase2HpPct = 0;       // 生命降到该百分比时进入二阶段
        public int phase2AtkBonus;
        public int phase2ArmorBonus;

        [Header("特殊行为（每 N 回合释放，其余回合普通攻击）")]
        public IntentType specialIntent = IntentType.Attack;
        public int specialInterval = 3;
        public int specialValue = 0;       // 连击次数 / 治疗量 / 护甲量 / 加攻量
        public int specialMultPct = 160;   // Charge 蓄力重击倍率（%）

        [Header("美术")]
        public Sprite sprite;
        public Color tint = Color.white;
    }
}
