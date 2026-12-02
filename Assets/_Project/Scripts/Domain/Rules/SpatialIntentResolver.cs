// ============================================================
// SpatialIntentResolver.cs -- Space-Aware Enemy Intent Engine
// Pushing melee bruisers out of Zone 0 downgrades their attack;
// pulling ranged casters into Zone 0 interrupts & exposes them!
// ============================================================
using System;

namespace ElementCorridor.Domain
{
    public static class SpatialIntentResolver
    {
        public static int ComputeEffectiveAttack(BattleState state, EnemyInstance e, int baseAttack)
        {
            float dmg = baseAttack - e.AtkDebuffThisTurn;
            if (dmg < 1f) dmg = 1f;

            // Frost terrain reduces attack by 20%
            if (state.Zones[e.ZoneIndex].Terrain == ZoneTerrain.Frost)
                dmg *= 0.80f;

            // OffBalance reduces attack by 15%
            if (e.GetMark(MarkType.OffBalance) > 0)
                dmg *= 0.85f;

            // Clash Mist accuracy penalty reduces damage by 35%
            if (e.AccuracyDownTurns > 0)
                dmg *= 0.65f;

            // Dread passive: +25% when player HP < 50%
            if (e.Passive == EnemyPassiveKind.Dread && state.Player.Hp < state.Player.MaxHp * 0.5f)
                dmg *= 1.25f;

            return Math.Max(1, (int)Math.Round(dmg));
        }

        public static EnemyIntentSpec ComputeIntent(BattleState state, EnemyInstance e)
        {
            if (e == null || !e.IsAlive) return null;

            if (e.StunnedTurns > 0)
            {
                return new EnemyIntentSpec
                {
                    Kind = IntentKind.Staggered,
                    Damage = 0,
                    Hits = 0,
                    Label = "冻结停滞"
                };
            }

            bool willUseSpecial = e.SpecialInterval > 0 && (e.SpecialTimer + 1 >= e.SpecialInterval);

            // 1. MeleeBruiser: deadly in Zone 0; downgraded to Advance+LightHit in Zone 1/2!
            if (e.Archetype == EnemyArchetype.MeleeBruiser)
            {
                if (e.ZoneIndex > 0)
                {
                    int lightDmg = ComputeEffectiveAttack(state, e, Math.Max(3, (int)Math.Round(e.Attack * 0.40f)));
                    return new EnemyIntentSpec
                    {
                        Kind = IntentKind.AdvanceStrike,
                        Damage = lightDmg,
                        Hits = 1,
                        Label = "突进前廊 " + lightDmg
                    };
                }

                if (willUseSpecial)
                {
                    return BuildSpecialIntent(state, e);
                }

                int meleeDmg = ComputeEffectiveAttack(state, e, e.Attack);
                return new EnemyIntentSpec
                {
                    Kind = IntentKind.MeleeStrike,
                    Damage = meleeDmg,
                    Hits = 1,
                    Label = "重劈 " + meleeDmg
                };
            }

            // 2. RangedCaster: thrives in Zone 1/2; pulled into Zone 0 gets disrupted & exposed!
            if (e.Archetype == EnemyArchetype.RangedCaster)
            {
                if (e.ZoneIndex == 0)
                {
                    int panicDmg = ComputeEffectiveAttack(state, e, Math.Max(3, (int)Math.Round(e.Attack * 0.50f)));
                    return new EnemyIntentSpec
                    {
                        Kind = IntentKind.AdvanceStrike, // retreats back to Zone 1 after light poke
                        Damage = panicDmg,
                        Hits = 1,
                        SecondaryValue = 1, // +1 = retreat right
                        Label = "受扰后撤 " + panicDmg
                    };
                }

                if (willUseSpecial)
                {
                    return BuildSpecialIntent(state, e);
                }

                int castDmg = ComputeEffectiveAttack(state, e, e.Attack);
                return new EnemyIntentSpec
                {
                    Kind = IntentKind.RangedCast,
                    Damage = castDmg,
                    Hits = 1,
                    Label = "法术飞弹 " + castDmg
                };
            }

            // 3. Skirmisher & Boss: flexible with special cadence
            if (willUseSpecial)
            {
                return BuildSpecialIntent(state, e);
            }

            int stdDmg = ComputeEffectiveAttack(state, e, e.Attack);
            return new EnemyIntentSpec
            {
                Kind = e.ZoneIndex == 0 ? IntentKind.MeleeStrike : IntentKind.RangedCast,
                Damage = stdDmg,
                Hits = 1,
                Label = "攻击 " + stdDmg
            };
        }

        private static EnemyIntentSpec BuildSpecialIntent(BattleState state, EnemyInstance e)
        {
            switch (e.SpecialKind)
            {
                case IntentKind.HeavyCharge:
                    int heavyDmg = ComputeEffectiveAttack(state, e, (int)Math.Round(e.Attack * (e.SpecialValue / 100.0)));
                    return new EnemyIntentSpec
                    {
                        Kind = IntentKind.HeavyCharge,
                        Damage = heavyDmg,
                        Hits = 1,
                        Label = (e.Role == EnemyRole.Boss ? "领主蓄力 " : "蓄力重击 ") + heavyDmg
                    };

                case IntentKind.MultiStrike:
                    int hits = Math.Max(2, e.SpecialValue);
                    int perHit = ComputeEffectiveAttack(state, e, Math.Max(2, (int)Math.Round(e.Attack * 0.55f)));
                    return new EnemyIntentSpec
                    {
                        Kind = IntentKind.MultiStrike,
                        Damage = perHit,
                        Hits = hits,
                        Label = "连击 " + perHit + "×" + hits
                    };

                case IntentKind.Fortify:
                    return new EnemyIntentSpec
                    {
                        Kind = IntentKind.Fortify,
                        Damage = 0,
                        Hits = 0,
                        SecondaryValue = e.SpecialValue,
                        Label = "铁壁护甲 +" + e.SpecialValue
                    };

                case IntentKind.HealAllies:
                    return new EnemyIntentSpec
                    {
                        Kind = IntentKind.HealAllies,
                        Damage = 0,
                        Hits = 0,
                        SecondaryValue = e.SpecialValue,
                        Label = "群体治疗 +" + e.SpecialValue
                    };

                case IntentKind.HealSelf:
                    return new EnemyIntentSpec
                    {
                        Kind = IntentKind.HealSelf,
                        Damage = 0,
                        Hits = 0,
                        SecondaryValue = e.SpecialValue,
                        Label = "潮汐回复 +" + e.SpecialValue
                    };

                case IntentKind.InfuseZone:
                    int infuseDmg = ComputeEffectiveAttack(state, e, (int)Math.Round(e.Attack * 0.85f));
                    return new EnemyIntentSpec
                    {
                        Kind = IntentKind.InfuseZone,
                        Damage = infuseDmg,
                        Hits = 1,
                        InfuseTerrain = e.SpecialTerrain,
                        InfuseZoneIndex = 0,
                        InfuseDuration = 2,
                        Label = "地脉震荡 " + infuseDmg
                    };

                case IntentKind.BuffAttack:
                    return new EnemyIntentSpec
                    {
                        Kind = IntentKind.BuffAttack,
                        Damage = 0,
                        Hits = 0,
                        SecondaryValue = e.SpecialValue,
                        Label = "战吼强化 +" + e.SpecialValue
                    };

                default:
                    int fallback = ComputeEffectiveAttack(state, e, e.Attack);
                    return new EnemyIntentSpec
                    {
                        Kind = IntentKind.MeleeStrike,
                        Damage = fallback,
                        Hits = 1,
                        Label = "攻击 " + fallback
                    };
            }
        }
    }
}
