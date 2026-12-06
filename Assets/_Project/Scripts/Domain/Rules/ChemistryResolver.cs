// ============================================================
// ChemistryResolver.cs -- The 4 Universal Emergent Chemistry Laws
// 1. Infuse  2. Detonate  3. Conduct  4. Clash
// Original naming, dead-corpse filtering, Boss freeze resistance,
// and unified Boss Phase 2 check on ALL damage sources.
// ============================================================
using System;
using System.Collections.Generic;

namespace ElementCorridor.Domain
{
    public sealed class ChemistryResolver
    {
        /// <summary>Applies damage to an enemy (armor/vulnerable/shock/terrain/phase2 unified).</summary>
        public int ApplyDamage(
            BattleState state,
            EnemyInstance target,
            int rawDamage,
            ElementType element,
            bool isDirectCardHit,
            bool ignoreArmor,
            string sourceTag,
            List<IBattleEvent> events,
            out bool evaded)
        {
            evaded = false;
            if (target == null || !target.IsAlive || rawDamage <= 0) return 0;

            // Wind Gale passive: evade direct card hit completely (blocks marks & triggers too!)
            if (isDirectCardHit && target.Passive == EnemyPassiveKind.Gale && target.PassiveValue > 0)
            {
                if (state.Rng.Range(0, 100) < target.PassiveValue)
                {
                    evaded = true;
                    events.Add(new DamageDealtEvent
                    {
                        TargetEnemyId = target.RuntimeId,
                        RawAmount = rawDamage,
                        FinalHpDamage = 0,
                        ArmorMitigated = 0,
                        Element = element,
                        Evaded = true,
                        Fatal = false,
                        SourceTag = sourceTag
                    });
                    return 0;
                }
            }

            // Core: Resonant Prism adds flat damage to every elemental reaction hit
            if (sourceTag == "chemistry" && state.Player.HasCore("core_resonant_prism"))
                rawDamage += 4;

            float dmg = rawDamage;

            // v2.4: elemental damage bonuses (Rainbow Gem + element cores)
            if (element != ElementType.None)
            {
                if (state.Player.ElementBonusPct > 0)
                    dmg *= 1f + state.Player.ElementBonusPct / 100f;
                if (element == ElementType.Fire && state.Player.FireBonusPct > 0)
                    dmg *= 1f + state.Player.FireBonusPct / 100f;
                if ((element == ElementType.Ice || element == ElementType.Poison) && state.Player.IceBonusPct > 0)
                    dmg *= 1f + state.Player.IceBonusPct / 100f;
                if (element == ElementType.Thunder && state.Player.ThunderBonusPct > 0)
                    dmg *= 1f + state.Player.ThunderBonusPct / 100f;
            }

            // v2.4: replace/melt counter may stack a reaction damage percentage
            if (sourceTag == "chemistry" && state.Player.ReactionBonusPct > 0)
                dmg *= 1f + state.Player.ReactionBonusPct / 100f;

            // Player temp damage mult applies to direct card hits
            if (isDirectCardHit && state.Player.TempDamageMult > 0f)
                dmg *= (1f + state.Player.TempDamageMult);

            // Pure Overdrive Echo bonus (+50% for matching element)
            if (isDirectCardHit && state.Echo.PureOverdriveElement == element && state.Echo.PureOverdriveBonusPct > 0)
                dmg *= (1f + state.Echo.PureOverdriveBonusPct / 100f);

            // Corridor Scorched terrain: +20% Fire damage
            ZoneTerrain terrain = state.Zones[target.ZoneIndex].Terrain;
            if (terrain == ZoneTerrain.Scorched && element == ElementType.Fire)
                dmg *= 1.20f;

            // Corridor Charged terrain: +25% chemistry damage
            if (!isDirectCardHit && terrain == ZoneTerrain.Charged && sourceTag == "chemistry")
                dmg *= 1.25f;

            // Shock mark: +25% next elemental/chemistry damage (consumed if elemental/chemistry)
            if (element != ElementType.None && target.GetMark(MarkType.Shock) > 0)
            {
                dmg *= 1.25f;
            }

            // Vulnerable (e.g. pulled caster into Zone 0): +25%
            if (target.VulnerableTurns > 0)
                dmg *= 1.25f;

            // Wet terrain shreds 2 armor on hit
            if (terrain == ZoneTerrain.Wet && target.Armor > 0)
                target.Armor = Math.Max(0, target.Armor - 2);

            int computed = Math.Max(1, (int)Math.Round(dmg));
            int armorMitigated = 0;
            if (!ignoreArmor && target.Armor > 0)
            {
                // Armor absorbs up to 50% of hit, at least 1 damage gets through
                armorMitigated = Math.Min(target.Armor, computed / 2);
                computed = Math.Max(1, computed - armorMitigated);
            }

            target.Hp -= computed;
            bool fatal = target.Hp <= 0;
            if (fatal) target.Hp = 0;

            events.Add(new DamageDealtEvent
            {
                TargetEnemyId = target.RuntimeId,
                RawAmount = rawDamage,
                FinalHpDamage = computed,
                ArmorMitigated = armorMitigated,
                Element = element,
                Evaded = false,
                Fatal = fatal,
                SourceTag = sourceTag
            });

            // Sanctify mark: hitting sanctified target heals 3 HP (or +4 ward if full HP)
            if (isDirectCardHit && target.GetMark(MarkType.Sanctify) > 0 && state.Player.Hp > 0)
            {
                if (state.Player.Hp < state.Player.MaxHp)
                {
                    int before = state.Player.Hp;
                    state.Player.Hp = Math.Min(state.Player.MaxHp, state.Player.Hp + 3);
                    events.Add(new PlayerHealedEvent { Amount = 3, ActualHealed = state.Player.Hp - before, NewHp = state.Player.Hp });
                }
                else
                {
                    state.Player.WardAmount += 4;
                    state.Player.WardElement = ElementType.Light;
                    events.Add(new WardGainedEvent { Amount = 4, Element = ElementType.Light, NewTotalWard = state.Player.WardAmount });
                }
            }

            if (fatal)
            {
                events.Add(new ActorDiedEvent { EnemyId = target.RuntimeId, DisplayName = target.DisplayName });
            }
            else
            {
                // Unified Boss Phase 2 check on EVERY damage source (direct, reaction, DoT, collision)!
                CheckBossPhase2(state, target, events);
            }

            return computed;
        }

        public void CheckBossPhase2(BattleState state, EnemyInstance e, List<IBattleEvent> events)
        {
            if (e == null || !e.IsAlive || e.Role != EnemyRole.Boss || e.Phase2Triggered || e.Phase2HpPct <= 0)
                return;
            if (e.Hp > e.MaxHp * e.Phase2HpPct / 100f) return;

            e.Phase2Triggered = true;
            e.Attack += e.Phase2AtkBonus;
            e.Armor += e.Phase2ArmorBonus;
            if (e.SpecialInterval > 1) e.SpecialInterval--;

            if (e.Phase2ZoneTerrain != ZoneTerrain.Neutral)
            {
                InfuseZone(state, e.ZoneIndex, e.Phase2ZoneTerrain, 3, events);
            }

            e.CurrentIntent = SpatialIntentResolver.ComputeIntent(state, e);
            events.Add(new BossPhaseChangedEvent
            {
                EnemyId = e.RuntimeId,
                AtkBonus = e.Phase2AtkBonus,
                ArmorBonus = e.Phase2ArmorBonus,
                InfusedTerrain = e.Phase2ZoneTerrain
            });
        }

        /// <summary>Law 1 (Infuse) + Law 4 (Clash): applies mark to an ALIVE enemy.</summary>
        public void ApplyMark(BattleState state, EnemyInstance target, MarkType mark, int amount, List<IBattleEvent> events)
        {
            if (target == null || !target.IsAlive || amount <= 0) return;

            // Law 4 Clash: Burn + Chill => Mist (骤雾) + Wet terrain!
            if (mark == MarkType.Chill && target.GetMark(MarkType.Burn) > 0)
            {
                TriggerMistClash(state, target, events);
                return;
            }
            if (mark == MarkType.Burn && target.GetMark(MarkType.Chill) > 0)
            {
                TriggerMistClash(state, target, events);
                return;
            }

            // Special Chill -> Freeze logic with Boss/Elite Freeze Resistance!
            if (mark == MarkType.Chill)
            {
                if (target.FreezeImmuneTurns > 0)
                {
                    // Instead of perma-freeze, deal brittle damage + armor shred so Ice stays viable vs Bosses!
                    target.Armor = Math.Max(0, target.Armor - 4);
                    bool dummyEvade;
                    ApplyDamage(state, target, 10 * amount, ElementType.Ice, false, false, "brittle_ice", events, out dummyEvade);
                    events.Add(new MarkAppliedEvent
                    {
                        TargetEnemyId = target.RuntimeId,
                        Mark = MarkType.Chill,
                        Delta = 0,
                        NewValue = 0,
                        TriggeredFreeze = false,
                        BlockedByFreezeImmune = true
                    });
                    return;
                }

                int nextChill = target.GetMark(MarkType.Chill) + amount;
                int freezeThreshold = (target.Role == EnemyRole.Minion) ? 1 : 2;
                bool triggeredFreeze = false;

                if (nextChill >= freezeThreshold)
                {
                    nextChill = 0;
                    target.StunnedTurns = Math.Max(target.StunnedTurns, 1);
                    triggeredFreeze = true;
                    // Elite & Boss gain 2 turns of Freeze Immunity after being frozen once
                    if (target.Role != EnemyRole.Minion)
                    {
                        target.FreezeImmuneTurns = 2;
                    }
                    target.CurrentIntent = SpatialIntentResolver.ComputeIntent(state, target);
                }

                target.SetMark(MarkType.Chill, nextChill);
                events.Add(new MarkAppliedEvent
                {
                    TargetEnemyId = target.RuntimeId,
                    Mark = MarkType.Chill,
                    Delta = amount,
                    NewValue = nextChill,
                    TriggeredFreeze = triggeredFreeze,
                    BlockedByFreezeImmune = false
                });
                return;
            }

            int current = target.GetMark(mark);
            int updated;
            if (mark == MarkType.Poison)
            {
                updated = Math.Min(8, current + amount);
            }
            else if (mark == MarkType.Burn)
            {
                updated = current + amount;
            }
            else
            {
                // Duration-based marks (Shock, OffBalance, Sanctify) refresh/extend
                updated = Math.Max(current, amount);
            }

            target.SetMark(mark, updated);
            events.Add(new MarkAppliedEvent
            {
                TargetEnemyId = target.RuntimeId,
                Mark = mark,
                Delta = amount,
                NewValue = updated,
                TriggeredFreeze = false,
                BlockedByFreezeImmune = false
            });

            // Recompute intent if OffBalance applied
            if (mark == MarkType.OffBalance)
            {
                target.CurrentIntent = SpatialIntentResolver.ComputeIntent(state, target);
            }
        }

        /// <summary>Law 4 Clash: Fire + Ice => Mist (骤雾) -> Wet terrain + accuracy penalty.</summary>
        public void TriggerMistClash(BattleState state, EnemyInstance target, List<IBattleEvent> events)
        {
            if (target == null || !target.IsAlive) return;

            bool hasFrostFireCore = state.Player.HasCore("core_frost_fire");
            if (!hasFrostFireCore)
            {
                target.SetMark(MarkType.Burn, 0);
            }
            target.SetMark(MarkType.Chill, 0);

            int zoneIdx = target.ZoneIndex;
            InfuseZone(state, zoneIdx, ZoneTerrain.Wet, 3, events);

            var inZone = state.GetAliveEnemiesInZone(zoneIdx);
            int totalDmg = 0;
            for (int i = 0; i < inZone.Count; i++)
            {
                inZone[i].AccuracyDownTurns = Math.Max(inZone[i].AccuracyDownTurns, 1);
                inZone[i].CurrentIntent = SpatialIntentResolver.ComputeIntent(state, inZone[i]);
            }

            if (hasFrostFireCore)
            {
                bool ev;
                totalDmg = ApplyDamage(state, target, 16, ElementType.Ice, false, false, "chemistry", events, out ev);
            }

            // Staff passive: Frost-Thunder Prism gains 4 ward on Mist clash
            if (state.Player.StaffId == "staff_frost_prism")
            {
                state.Player.WardAmount += 4;
                state.Player.WardElement = ElementType.Ice;
                events.Add(new WardGainedEvent { Amount = 4, Element = ElementType.Ice, NewTotalWard = state.Player.WardAmount });
            }

            events.Add(new ClashEvent
            {
                ClashKey = "骤雾",
                ZoneIndex = zoneIdx,
                NewTerrain = ZoneTerrain.Wet,
                DamageDealt = totalDmg
            });
        }

        /// <summary>Infuses a corridor zone with terrain, resolving terrain Clash if opposing.</summary>
        public void InfuseZone(BattleState state, int zoneIndex, ZoneTerrain terrain, int duration, List<IBattleEvent> events)
        {
            if (zoneIndex < 0 || zoneIndex >= 3) return;
            CorridorZoneState zone = state.Zones[zoneIndex];
            ZoneTerrain old = zone.Terrain;

            // Terrain Clash: Fire on Toxic => Miasma Blast (瘴爆)!
            if (terrain == ZoneTerrain.Scorched && old == ZoneTerrain.Toxic)
            {
                zone.Terrain = ZoneTerrain.Neutral;
                zone.RemainingTurns = 0;
                int totalDmg = 0;
                var victims = state.GetAliveEnemiesInZone(zoneIndex);
                for (int i = 0; i < victims.Count; i++)
                {
                    int poison = victims[i].GetMark(MarkType.Poison);
                    int blastDmg = 12 + poison * 5;
                    bool ev;
                    totalDmg += ApplyDamage(state, victims[i], blastDmg, ElementType.Fire, false, false, "chemistry", events, out ev);
                }
                events.Add(new ClashEvent { ClashKey = "瘴爆", ZoneIndex = zoneIndex, NewTerrain = ZoneTerrain.Neutral, DamageDealt = totalDmg });
                return;
            }

            // Terrain Clash: Fire on Frost or Ice on Scorched => Wet + Mist!
            if ((terrain == ZoneTerrain.Scorched && old == ZoneTerrain.Frost) ||
                (terrain == ZoneTerrain.Frost && old == ZoneTerrain.Scorched))
            {
                zone.Terrain = ZoneTerrain.Wet;
                zone.RemainingTurns = 3;
                var victims = state.GetAliveEnemiesInZone(zoneIndex);
                for (int i = 0; i < victims.Count; i++)
                {
                    victims[i].AccuracyDownTurns = Math.Max(victims[i].AccuracyDownTurns, 1);
                    victims[i].CurrentIntent = SpatialIntentResolver.ComputeIntent(state, victims[i]);
                }
                events.Add(new ClashEvent { ClashKey = "骤雾", ZoneIndex = zoneIndex, NewTerrain = ZoneTerrain.Wet, DamageDealt = 0 });
                return;
            }

            zone.Terrain = terrain;
            zone.RemainingTurns = (terrain == ZoneTerrain.Neutral) ? 0 : Math.Max(1, duration);
            events.Add(new ZoneInfusedEvent
            {
                ZoneIndex = zoneIndex,
                OldTerrain = old,
                NewTerrain = terrain,
                Duration = zone.RemainingTurns
            });

            // Recompute intents for enemies in zone (e.g. Frost reduces enemy atk)
            var inZone = state.GetAliveEnemiesInZone(zoneIndex);
            for (int i = 0; i < inZone.Count; i++)
            {
                inZone[i].CurrentIntent = SpatialIntentResolver.ComputeIntent(state, inZone[i]);
            }
        }

        /// <summary>
        /// Law 2 (Detonate) + Law 3 (Conduct):
        /// Detonates ALL eligible marks on an ALIVE target, then conducts across Wet/Charged/Scorched/Toxic zones!
        /// </summary>
        public bool DetonateAndConduct(
            BattleState state,
            EnemyInstance target,
            ElementType triggerElement,
            bool fullConductionDamage,
            float powerScale,
            List<IBattleEvent> events)
        {
            if (target == null || !target.IsAlive) return false;

            int burn = target.GetMark(MarkType.Burn);
            int chill = target.GetMark(MarkType.Chill);
            int poison = target.GetMark(MarkType.Poison);
            bool anyDetonated = false;

            // 1. Detonate Burn -> 裂爆 (zone AoE) or 炽流 (spread burn + zone dmg)
            if (burn > 0)
            {
                anyDetonated = true;
                target.SetMark(MarkType.Burn, 0);
                var chem = new ChemistryTriggeredEvent
                {
                    ReactionKey = triggerElement == ElementType.Thunder ? "裂爆" : "炽流",
                    TriggerElement = triggerElement,
                    PrimaryEnemyId = target.RuntimeId
                };

                int baseDmg = Math.Max(1, (int)Math.Round(burn * 6 * powerScale));
                var inZone = state.GetAliveEnemiesInZone(target.ZoneIndex);
                for (int i = 0; i < inZone.Count; i++)
                {
                    bool ev;
                    int dealt = ApplyDamage(state, inZone[i], baseDmg, triggerElement, false, false, "chemistry", events, out ev);
                    chem.TotalDamage += dealt;
                    chem.AffectedEnemyIds.Add(inZone[i].RuntimeId);
                    if (triggerElement == ElementType.Wind && inZone[i].IsAlive && inZone[i] != target)
                    {
                        ApplyMark(state, inZone[i], MarkType.Burn, Math.Max(1, burn), events);
                    }
                }
                events.Add(chem);
            }

            // 2. Detonate Chill -> 脆裂 (armor shatter + dmg) or 凛狱 (zone chill)
            if (chill > 0 && target.IsAlive)
            {
                anyDetonated = true;
                target.SetMark(MarkType.Chill, 0);
                var chem = new ChemistryTriggeredEvent
                {
                    ReactionKey = triggerElement == ElementType.Thunder ? "脆裂" : "凛狱",
                    TriggerElement = triggerElement,
                    PrimaryEnemyId = target.RuntimeId
                };

                int shred = (int)Math.Ceiling(target.Armor * 0.5);
                bool hadNoArmor = target.Armor <= 0;
                target.Armor = Math.Max(0, target.Armor - shred);

                int dmg = Math.Max(1, (int)Math.Round((hadNoArmor ? 18 : 12) * powerScale));
                bool ev;
                chem.TotalDamage += ApplyDamage(state, target, dmg, triggerElement, false, false, "chemistry", events, out ev);
                chem.AffectedEnemyIds.Add(target.RuntimeId);

                if (triggerElement == ElementType.Wind)
                {
                    var others = state.GetAliveEnemiesInZone(target.ZoneIndex);
                    for (int i = 0; i < others.Count; i++)
                    {
                        if (others[i] != target && others[i].IsAlive)
                        {
                            ApplyMark(state, others[i], MarkType.Chill, 1, events);
                            chem.AffectedEnemyIds.Add(others[i].RuntimeId);
                        }
                    }
                }
                events.Add(chem);
            }

            // 3. Detonate Poison -> 蚀电 (armor-piercing burst) or 瘴潮 (spread poison to zone & adjacent!)
            if (poison > 0 && target.IsAlive)
            {
                anyDetonated = true;
                var chem = new ChemistryTriggeredEvent
                {
                    ReactionKey = triggerElement == ElementType.Thunder ? "蚀电" : "瘴潮",
                    TriggerElement = triggerElement,
                    PrimaryEnemyId = target.RuntimeId
                };

                if (triggerElement == ElementType.Thunder)
                {
                    target.SetMark(MarkType.Poison, 0);
                    int dmg = Math.Max(1, (int)Math.Round(poison * 7 * powerScale));
                    bool ev;
                    chem.TotalDamage += ApplyDamage(state, target, dmg, ElementType.Thunder, false, true, "chemistry", events, out ev);
                    chem.AffectedEnemyIds.Add(target.RuntimeId);
                }
                else
                {
                    // Wind spreads poison to all ALIVE enemies in same and adjacent zones!
                    int spreadAmount = Math.Max(1, (int)Math.Ceiling(poison * 0.6 * powerScale));
                    var alive = state.GetAliveEnemies();
                    for (int i = 0; i < alive.Count; i++)
                    {
                        EnemyInstance other = alive[i];
                        if (other != target && Math.Abs(other.ZoneIndex - target.ZoneIndex) <= 1)
                        {
                            ApplyMark(state, other, MarkType.Poison, spreadAmount, events);
                            chem.AffectedEnemyIds.Add(other.RuntimeId);
                        }
                    }
                }
                events.Add(chem);
            }

            // Fallback: if nothing to detonate and target still alive, apply trigger element mark
            if (!anyDetonated && target.IsAlive)
            {
                MarkType fallback = triggerElement == ElementType.Thunder ? MarkType.Shock : MarkType.OffBalance;
                ApplyMark(state, target, fallback, 2, events);
            }

            // Law 3 (Conduct): Zone terrain conduction!
            TryZoneConduction(state, target, triggerElement, fullConductionDamage, powerScale, events);

            return anyDetonated;
        }

        public void TryZoneConduction(
            BattleState state,
            EnemyInstance primary,
            ElementType triggerElement,
            bool fullDamage,
            float powerScale,
            List<IBattleEvent> events)
        {
            int srcZone = primary.ZoneIndex;
            ZoneTerrain terrain = state.Zones[srcZone].Terrain;

            bool thunderConducts = triggerElement == ElementType.Thunder &&
                                   (terrain == ZoneTerrain.Wet || terrain == ZoneTerrain.Charged);
            bool windConducts = triggerElement == ElementType.Wind &&
                                (terrain == ZoneTerrain.Scorched || terrain == ZoneTerrain.Toxic);

            if (!thunderConducts && !windConducts) return;

            var conductiveZones = new List<int> { srcZone };
            // Chain to adjacent matching conductive zones!
            for (int delta = -1; delta <= 1; delta += 2)
            {
                int adj = srcZone + delta;
                if (adj >= 0 && adj < 3)
                {
                    ZoneTerrain adjT = state.Zones[adj].Terrain;
                    if (thunderConducts && (adjT == ZoneTerrain.Wet || adjT == ZoneTerrain.Charged))
                        conductiveZones.Add(adj);
                    else if (windConducts && (adjT == ZoneTerrain.Scorched || adjT == ZoneTerrain.Toxic))
                        conductiveZones.Add(adj);
                }
            }

            var condEvt = new ConductionEvent
            {
                Element = triggerElement,
                SourceZoneIndex = srcZone,
                TargetZoneIndex = conductiveZones[conductiveZones.Count - 1]
            };

            int conductDmg = Math.Max(1, (int)Math.Round((fullDamage ? 10 : 6) * powerScale));
            if (state.Player.HasCore("core_tuning_fork")) conductDmg += 3;
            for (int zi = 0; zi < conductiveZones.Count; zi++)
            {
                var victims = state.GetAliveEnemiesInZone(conductiveZones[zi]);
                for (int i = 0; i < victims.Count; i++)
                {
                    EnemyInstance v = victims[i];
                    if (v == primary) continue;
                    bool ev;
                    ApplyDamage(state, v, conductDmg, triggerElement, false, false, "chemistry", events, out ev);
                    if (v.IsAlive)
                    {
                        if (thunderConducts) ApplyMark(state, v, MarkType.Shock, 2, events);
                        else if (terrain == ZoneTerrain.Scorched) ApplyMark(state, v, MarkType.Burn, 1, events);
                        else if (terrain == ZoneTerrain.Toxic) ApplyMark(state, v, MarkType.Poison, 1, events);
                    }
                    condEvt.AffectedEnemyIds.Add(v.RuntimeId);
                }
            }

            if (condEvt.AffectedEnemyIds.Count > 0)
            {
                events.Add(condEvt);

                // Staff passive: Frost-Thunder Prism gains 4 ward on Wet conduction
                if (state.Player.StaffId == "staff_frost_prism" && thunderConducts)
                {
                    state.Player.WardAmount += 4;
                    state.Player.WardElement = ElementType.Ice;
                    events.Add(new WardGainedEvent { Amount = 4, Element = ElementType.Ice, NewTotalWard = state.Player.WardAmount });
                }
            }
        }
    }
}
