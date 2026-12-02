// ============================================================
// EnemyState.cs —— 敌人运行时状态，对应 buildEnemy 返回对象
// ============================================================
using System.Collections.Generic;

namespace ElementCorridor
{
    public class EnemyState
    {
        public string name;
        public EnemyFaction faction;
        public EnemyRole role;
        public EnemyData source;
        public int hp;
        public int maxHp;
        public int atk;
        public int baseAtk;
        public int def;
        public int baseDef;
        public int armor;
        public IntentType intent;
        public bool elite;
        public bool isBoss;

        // 阵营被动与 Boss 阶段
        public EnemyPassive passive;
        public int passiveValue;
        public bool phase2;
        public int phase2HpPct;
        public int phase2AtkBonus;
        public int phase2ArmorBonus;

        // 特殊行为（数据驱动）
        public int specialTimer;
        public int specialInterval = 3;
        public int specialValue;
        public int specialMultPct = 160;
        public IntentType specialIntent = IntentType.Attack;

        public int stunned;          // 被冻结剩余回合
        public int fireMarkDamage = ElementMeta.FireMarkDmg;  // 焚风强化后的灼烧伤害
        public float poisonMarkMult = 1f;                     // 瘴风强化后的中毒倍率
        public Dictionary<ElementType, Mark> marks = new Dictionary<ElementType, Mark>();

        public bool IsAlive()
        {
            return hp > 0;
        }

        public bool HasMark(ElementType el)
        {
            return marks.TryGetValue(el, out var m) && m.turns > 0;
        }

        public Mark GetMark(ElementType el)
        {
            return marks.TryGetValue(el, out var m) ? m : null;
        }

        /// <summary>施加印记：毒可叠层（上限5），其余覆盖并刷新回合。</summary>
        public void AddMark(ElementType el, int duration)
        {
            if (el == ElementType.Poison)
            {
                if (marks.TryGetValue(ElementType.Poison, out var pm))
                {
                    pm.stacks = System.Math.Min(ElementMeta.MaxPoisonStacks, pm.stacks + 1);
                    pm.turns = duration;
                }
                else
                {
                    marks[ElementType.Poison] = new Mark(ElementType.Poison) { turns = duration, stacks = 1 };
                }
            }
            else
            {
                marks[el] = new Mark(el) { turns = duration, stacks = 1 };
            }
        }

        /// <summary>所有印记回合数 -1，到期移除。</summary>
        public void TickMarks()
        {
            var expired = new List<ElementType>();
            foreach (var kv in marks)
            {
                kv.Value.turns--;
                if (kv.Value.turns <= 0) expired.Add(kv.Key);
            }
            foreach (var el in expired) marks.Remove(el);
        }

        public void RemoveMark(ElementType el)
        {
            marks.Remove(el);
        }
    }
}
