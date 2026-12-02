// ============================================================
// ReactionSystem.cs —— 元素联动，对应 tryReaction
// 纯逻辑：直接修改敌人状态，返回结果供表现层播放特效/音效。
// ============================================================
using System;
using System.Collections.Generic;

namespace ElementCorridor
{
    /// <summary>一次联动的结算结果（供表现层使用）。</summary>
    public class ReactionResult
    {
        public bool triggered;
        public string name;
        public ElementType triggerElement;
        public int damage;          // 主目标受到的联动伤害
        public bool aoe;
        public List<EnemyState> affected = new List<EnemyState>();
    }

    public class ReactionSystem
    {
        readonly List<EnemyState> _enemies;
        readonly int _markDuration;
        readonly List<ReactionConfig> _configs;

        public ReactionSystem(List<EnemyState> enemies, int markDuration,
            List<ReactionConfig> configs = null)
        {
            _enemies = enemies;
            _markDuration = markDuration;
            _configs = configs;
        }

        ReactionInfo FindConfig(ElementType mark, ElementType trigger)
        {
            if (_configs != null && _configs.Count > 0)
            {
                var c = _configs.Find(x => x.mark == mark && x.trigger == trigger);
                if (c != null)
                {
                    return new ReactionInfo
                    {
                        name = c.reactionName,
                        damage = c.damage,
                        perStack = c.perStack,
                        aoe = c.aoe,
                        freeze = c.freeze,
                        armorPct = c.armorPct,
                        spread = c.spread,
                        markDmg = c.markDmg,
                        markDmgMult = c.markDmgMult,
                    };
                }
                return null;
            }
            return ReactionTable.Find(mark, trigger);
        }

        /// <summary>按 火→冰→毒 顺序查找目标身上的印记源。</summary>
        public ElementType FindMark(EnemyState e)
        {
            if (e.HasMark(ElementType.Fire)) return ElementType.Fire;
            if (e.HasMark(ElementType.Ice)) return ElementType.Ice;
            if (e.HasMark(ElementType.Poison)) return ElementType.Poison;
            return ElementType.None;
        }

        /// <summary>引爆目标印记；无印记或无匹配联动返回 null。</summary>
        public ReactionResult TryReaction(EnemyState target, ElementType triggerEl)
        {
            ElementType markEl = FindMark(target);
            if (markEl == ElementType.None) return null;

            ReactionInfo info = FindConfig(markEl, triggerEl);
            if (info == null) return null;

            Mark mark = target.GetMark(markEl);
            target.RemoveMark(markEl);

            var result = new ReactionResult
            {
                triggered = true,
                name = info.name,
                triggerElement = triggerEl,
                aoe = info.aoe,
            };
            result.affected.Add(target);

            // 电解：按毒层数计算，仅主目标
            if (info.perStack > 0)
            {
                int st = mark != null ? mark.stacks : 1;
                result.damage = info.perStack * st;
                target.hp -= result.damage;
                return result;
            }

            int dmg = info.damage;
            result.damage = dmg;

            // 主目标固定伤害
            if (dmg > 0) target.hp -= dmg;

            if (info.freeze > 0) target.stunned = info.freeze;

            if (info.armorPct > 0)
            {
                int reduce = (int)Math.Round(target.armor * info.armorPct);
                target.armor = Math.Max(0, target.armor - reduce);
            }

            // 范围：其他存活敌人同样受伤害
            if (info.aoe)
            {
                foreach (var o in _enemies)
                {
                    if (o != target && o.IsAlive())
                    {
                        if (dmg > 0) o.hp -= dmg;
                        if (info.freeze > 0) o.stunned = info.freeze;
                        result.affected.Add(o);
                    }
                }
            }

            // 扩散：把印记传播给没有该印记的其他敌人
            if (info.spread != ElementType.None)
            {
                foreach (var o in _enemies)
                {
                    if (o != target && !o.HasMark(info.spread))
                    {
                        o.AddMark(info.spread, _markDuration);
                        result.affected.Add(o);
                    }
                }
            }

            // 焚风/瘴风：强化场上对应印记的持续伤害
            if (info.markDmg > 0)
            {
                foreach (var o in _enemies)
                    if (o.HasMark(ElementType.Fire)) o.fireMarkDamage = info.markDmg;
            }
            if (info.markDmgMult > 1f)
            {
                foreach (var o in _enemies)
                    if (o.HasMark(ElementType.Poison)) o.poisonMarkMult = info.markDmgMult;
            }

            return result;
        }
    }
}
