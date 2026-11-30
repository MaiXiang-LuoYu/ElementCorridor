// ============================================================
// Enums.cs —— 全局枚举，对应 HTML 版 RULES 中的字符串常量
// ============================================================
namespace ElementCorridor
{
    /// <summary>元素类型。火/冰/毒为印记源，雷/风为引爆源，光为辅助。</summary>
    public enum ElementType
    {
        None = 0,
        Fire = 1,
        Ice = 2,
        Poison = 3,
        Thunder = 4,
        Wind = 5,
        Light = 6,
    }

    /// <summary>敌人所属世界阵营。与卡牌元素分开：水/岩/暗不出现在卡牌元素中。</summary>
    public enum EnemyFaction
    {
        Fire = 0,
        Water = 1,
        Thunder = 2,
        Wind = 3,
        Rock = 4,
        Dark = 5,
    }

    /// <summary>敌人定位。</summary>
    public enum EnemyRole
    {
        Minion = 0,
        Elite = 1,
        Boss = 2,
    }

    /// <summary>六面世界敌人的标志性被动。</summary>
    public enum EnemyPassive
    {
        None = 0,
        Ember = 1,      // 火：每次行动后攻击 +N
        Tide = 2,       // 水：行动后若生命低于60%，回复最大生命N%
        Static = 3,     // 雷：被卡牌命中时反伤N
        Gale = 4,       // 风：N% 概率闪避卡牌伤害
        Bulwark = 5,    // 岩：行动后获得N护甲
        Dread = 6,      // 暗：对生命低于50%的玩家伤害 +25%
    }

    /// <summary>卡牌类型。</summary>
    public enum CardType
    {
        Attack,     // 攻击
        Defense,    // 防御
        Special,    // 特殊
        Recover,    // 回复
    }

    /// <summary>敌人行动意图（用于行动预告）。</summary>
    public enum IntentType
    {
        Attack,       // 普通攻击
        MultiStrike,  // 多段连击
        Heal,         // 治疗
        Charge,       // 蓄力重击
        Fortify,      // 获得护甲
        Buff,         // 增益攻击
    }

    /// <summary>游戏阶段（有限状态机）。</summary>
    public enum Phase
    {
        Menu,       // 主菜单
        Pick,       // 选择起始元素
        Player,     // 玩家回合
        Enemy,      // 敌人回合
        Reward,     // 卡牌奖励
        Shop,       // 商店（Boss 前临时商店 / 局外商店）
        Win,        // 通关
        Lose,       // 失败
    }
}
