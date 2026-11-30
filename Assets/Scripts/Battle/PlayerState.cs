// ============================================================
// PlayerState.cs —— 玩家运行时状态，对应 HTML 中 G.player
// ============================================================
using System;

namespace ElementCorridor
{
    [Serializable]
    public class PlayerState
    {
        // 实时数值
        public int hp;
        public int maxHp;
        public int ap;
        public int maxAp;
        public int shield;

        // 局内临时增益
        public int tempDraw;          // 专注：本局每回合额外抽牌
        public float tempDmgMult;     // 战意：本局额外伤害倍率（0.25）

        // 局外永久天赋等级（来自存档）
        public int lifeLevel;
        public int apLevel;
        public int dmgLevel;
        public int drawLevel;

        /// <summary>根据基础配置与天赋等级计算初始/上限数值。</summary>
        public void Init(GameDatabase db, int life, int ap, int dmg, int draw)
        {
            lifeLevel = life;
            apLevel = ap;
            dmgLevel = dmg;
            drawLevel = draw;

            maxHp = db.maxHp + lifeLevel * 20;
            hp = maxHp;
            maxAp = db.apPerTurn + apLevel;
            ap = maxAp;
            shield = 0;
            tempDraw = 0;
            tempDmgMult = 0f;
        }

        /// <summary>每回合开始刷新 AP。</summary>
        public void RefreshAp()
        {
            ap = maxAp;
        }

        /// <summary>卡牌伤害倍率：永久锋锐（每级 +12%）+ 本局战意。</summary>
        public float DamageMult()
        {
            return 1f + dmgLevel * 0.12f + tempDmgMult;
        }

        /// <summary>每回合实际抽牌数：基础 5 + 洞察天赋 + 专注。</summary>
        public int DrawCount(GameDatabase db)
        {
            return db.drawCount + drawLevel + tempDraw;
        }
    }
}
