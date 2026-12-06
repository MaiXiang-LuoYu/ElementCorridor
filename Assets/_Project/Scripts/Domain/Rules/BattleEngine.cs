// ============================================================
// BattleEngine.cs -- Pure C# Deterministic Combat Engine
// Supports:
//  - 3-Zone Corridor + Push/Pull Spatial Intent Disruption
//  - 4-Law Emergent Chemistry (Infuse/Detonate/Conduct/Clash)
//  - 3-Slot Echo Cadence Resonance
//  - Elemental Ward (50% turn decay + element counter-effects)
//  - True Deck Cycling (Draw/Hand/Discard/Exhaust)
//  - Instant Single-Step Undo (blocked once hidden draw info revealed)
//  - Immediate Player Death Short-Circuit (no heal resurrection!)
// ============================================================
using System;
using System.Collections.Generic;

namespace ElementCorridor.Domain
{
    public sealed class BattleEngine
    {
        private readonly IGameCatalog _catalog;
        private readonly ChemistryResolver _chemistry = new ChemistryResolver();
        private BattleState _state;
        private BattleState _undoSnapshot;
        private bool _canUndo;

        public BattleState State
        {
            get { return _state; }
        }

        public bool CanUndo
        {
            get { return _canUndo && _undoSnapshot != null && _state != null && _state.Phase == BattlePhase.PlayerTurn; }
        }

        public void RestoreState(BattleState state, uint rngState)
        {
            _undoSnapshot = null;
            _canUndo = false;
            _state = state;
            if (_state != null)
                _state.Rng = new SeededRng(rngState);
        }

        public BattleEngine(IGameCatalog catalog)
        {
            _catalog = catalog;
        }

        public void LoadState(BattleState existingState)
        {
            _state = existingState;
            _undoSnapshot = null;
            _canUndo = false;
        }

        public List<IBattleEvent> StartBattle(
            EncounterDefinition encounter,
            StaffDefinition staff,
            IList<CardInstance> deckCards,
            int playerCurrentHp,
            int playerMaxHp,
            IList<string> ownedCoreIds,
            uint seed,
            int layerIndex = 1,
            IList<string> talentIds = null,
            int reactionBonusPct = 0,
            int elementalBonusPct = 0)
        {
            var events = new List<IBattleEvent>();
            _undoSnapshot = null;
            _canUndo = false;

            _state = new BattleState
            {
                Phase = BattlePhase.PlayerTurn,
                Turn = 0,
                ActIndex = encounter.ActIndex,
                LayerIndex = Math.Max(1, Math.Min(6, layerIndex)),
                Rng = new SeededRng(seed)
            };

            // Initialize player
            _state.Player.StaffId = staff.Id;
            _state.Player.MaxHp = playerMaxHp > 0 ? playerMaxHp : staff.StartingMaxHp;
            _state.Player.Hp = playerCurrentHp > 0 ? Math.Min(playerCurrentHp, _state.Player.MaxHp) : _state.Player.MaxHp;
            _state.Player.MaxAp = staff.StartingAp;
            _state.Player.Ap = staff.StartingAp;
            _state.Player.BaseDrawPerTurn = staff.StartingDraw;
            if (ownedCoreIds != null)
                _state.Player.OwnedCoreIds.AddRange(ownedCoreIds);

            // v2.4: permanent / run-scoped damage bonuses are resolved into battle state
            _state.Player.ReactionBonusPct = reactionBonusPct;
            _state.Player.ElementBonusPct = elementalBonusPct;
            if (_state.Player.HasCore("core_ember_lens")) _state.Player.FireBonusPct += 25;
            if (_state.Player.HasCore("core_glacier_sigil")) _state.Player.IceBonusPct += 25;
            if (_state.Player.HasCore("core_storm_anchor")) _state.Player.ThunderBonusPct += 25;
            if (_state.Player.HasCore("core_gilded_die")) _state.Player.ElementBonusPct += 5;
            if (_state.Player.HasCore("core_mirror_shard")) _state.Player.ReflectDamage = 14;
            if (_state.Player.HasCore("core_timekeeper")) _state.Player.LowHandDraw = true;

            // Core: Verdant Vial heals at combat start
            if (_state.Player.HasCore("core_verdant_vial") && _state.Player.Hp < _state.Player.MaxHp)
            {
                int before = _state.Player.Hp;
                _state.Player.Hp = Math.Min(_state.Player.MaxHp, _state.Player.Hp + 18);
                events.Add(new PlayerHealedEvent { Amount = 18, ActualHealed = _state.Player.Hp - before, NewHp = _state.Player.Hp });
            }

            // Core: Starflow Gear raises AP cap for the whole battle
            if (_state.Player.HasCore("core_starflow_gear"))
            {
                _state.Player.MaxAp += 1;
                _state.Player.Ap += 1;
            }

            // Initialize 3 corridor zones
            for (int z = 0; z < 3; z++)
            {
                ZoneTerrain initT = (encounter.InitialZones != null && z < encounter.InitialZones.Length)
                    ? encounter.InitialZones[z]
                    : ZoneTerrain.Neutral;
                _state.Zones[z] = new CorridorZoneState(z)
                {
                    Terrain = initT,
                    RemainingTurns = initT == ZoneTerrain.Neutral ? 0 : 3
                };
            }

            // Staff start-of-combat passive: Cinder Scepter infuses Zone 0 Scorched
            if (staff.Id == "staff_cinder_scepter")
            {
                _chemistry.InfuseZone(_state, 0, ZoneTerrain.Scorched, 2, events);
            }

            // 难度由回廊层数驱动：每深一层 HP +10%、攻击 +6%；幕内递增保留
            int depth = _state.LayerIndex - 1;
            float hpMult = 1f + 0.12f * encounter.ActIndex + 0.10f * depth;
            float atkMult = 1f + 0.06f * encounter.ActIndex + 0.06f * depth;
            for (int i = 0; i < encounter.Spawns.Count; i++)
            {
                EnemySpawnSpec sp = encounter.Spawns[i];
                EnemyDefinition def = _catalog.GetEnemy(sp.EnemyId);
                if (def == null) continue;

                int zone = sp.ZoneOverride >= 0 ? Math.Max(0, Math.Min(2, sp.ZoneOverride)) : def.PreferredZone;
                zone = FindZoneWithCapacity(zone);

                int hp = (int)Math.Round(def.MaxHp * hpMult);
                int atk = (int)Math.Round(def.BaseAttack * atkMult);
                var enemy = new EnemyInstance
                {
                    RuntimeId = _state.NextEnemyRuntimeId++,
                    DefinitionId = def.Id,
                    DisplayName = def.DisplayName,
                    Role = def.Role,
                    Archetype = def.Archetype,
                    ZoneIndex = zone,
                    Hp = hp,
                    MaxHp = hp,
                    Attack = atk,
                    BaseAttack = atk,
                    Armor = def.StartArmor,
                    Passive = def.Passive,
                    PassiveValue = def.PassiveValue,
                    Phase2HpPct = def.Phase2HpPct,
                    Phase2AtkBonus = def.Phase2AtkBonus,
                    Phase2ArmorBonus = def.Phase2ArmorBonus,
                    Phase2ZoneTerrain = def.Phase2ZoneTerrain,
                    SpecialInterval = def.SpecialInterval,
                    SpecialKind = def.SpecialKind,
                    SpecialValue = def.SpecialValue,
                    SpecialTerrain = def.SpecialTerrain
                };

                // 深层领主新机制：大招更频繁、威力更强、开局带甲；第 4 层起追加被动
                if (depth > 0 && def.Role == EnemyRole.Boss)
                {
                    enemy.SpecialInterval = Math.Max(1, def.SpecialInterval - depth / 2);
                    enemy.SpecialValue = (int)Math.Round(def.SpecialValue * (1f + 0.15f * depth));
                    enemy.Armor += 8 * depth;
                    if (depth >= 3 && enemy.Passive == EnemyPassiveKind.None)
                    {
                        enemy.Passive = (EnemyPassiveKind)(1 + (encounter.ActIndex % 6));
                        enemy.PassiveValue = 6;
                    }
                }
                _state.Enemies.Add(enemy);
            }

            // 层间天赋在战斗中的即时效果
            if (talentIds != null)
            {
                for (int t = 0; t < talentIds.Count; t++)
                {
                    string tid = talentIds[t];
                    if (tid == "talent_bulwark") _state.Player.WardAmount += 15;
                    else if (tid == "talent_insight") _state.Player.BaseDrawPerTurn += 1;
                    else if (tid == "talent_attunement")
                    {
                        ZoneTerrain[] pool = new[] { ZoneTerrain.Scorched, ZoneTerrain.Wet, ZoneTerrain.Frost, ZoneTerrain.Toxic, ZoneTerrain.Charged };
                        _chemistry.InfuseZone(_state, 0, pool[_state.Rng.Range(0, pool.Length)], 3, events);
                    }
                }
            }

            // Build draw pile (respect Innate cards placed on top)
            var innateCards = new List<CardInstance>();
            var normalCards = new List<CardInstance>();
            for (int i = 0; i < deckCards.Count; i++)
            {
                CardInstance ci = deckCards[i].Clone();
                ci.InstanceId = _state.NextCardInstanceId++;
                ci.RetainedThisTurn = false;
                ci.CostDeltaThisTurn = 0;
                CardDefinition cdef = _catalog.GetCard(ci.CardId);
                if (cdef != null && cdef.Innate) innateCards.Add(ci);
                else normalCards.Add(ci);
            }
            _state.Deck.DrawPile.AddRange(normalCards);
            _state.Deck.ShuffleDrawPile(_state.Rng);
            // Put innate cards on top (end of list since Draw pops from end)
            _state.Deck.DrawPile.AddRange(innateCards);

            events.Add(new BattleStartedEvent { EncounterId = encounter.Id, Turn = 1 });
            BeginPlayerTurn(events);
            return events;
        }

        public bool TryUndo()
        {
            if (!CanUndo) return false;
            _state = _undoSnapshot.Clone();
            _undoSnapshot = null;
            _canUndo = false;
            return true;
        }

        public int GetEffectiveCardCost(CardInstance ci)
        {
            CardDefinition def = _catalog.GetCard(ci.CardId);
            if (def == null) return 99;
            int cost = def.GetCost(ci.Upgraded) + ci.CostDeltaThisTurn;
            // Core: Twin Crystal reduces first Corridor card each turn by 1
            if (def.Category == CardCategory.Corridor &&
                _state.Player.HasCore("core_twin_crystal") &&
                _state.Player.CorridorCardsPlayedThisTurn == 0)
            {
                cost -= 1;
            }
            return Math.Max(0, cost);
        }

        public bool CanPlayCard(int cardInstanceId, int targetEnemyId, int targetZoneIndex, out string reason)
        {
            reason = null;
            if (_state == null || _state.Phase != BattlePhase.PlayerTurn)
            {
                reason = "Not player turn";
                return false;
            }
            CardInstance ci = _state.Deck.FindInHand(cardInstanceId);
            if (ci == null)
            {
                reason = "Card not in hand";
                return false;
            }
            CardDefinition def = _catalog.GetCard(ci.CardId);
            if (def == null || def.Unplayable)
            {
                reason = "Card is unplayable";
                return false;
            }
            int cost = GetEffectiveCardCost(ci);
            if (_state.Player.Ap < cost)
            {
                reason = "Insufficient AP";
                return false;
            }
            if (def.NeedsEnemyTarget())
            {
                EnemyInstance target = _state.FindEnemy(targetEnemyId);
                if (target == null || !target.IsAlive)
                {
                    reason = "Requires living enemy target";
                    return false;
                }
            }
            if (def.NeedsZoneTarget())
            {
                if (targetZoneIndex < 0 || targetZoneIndex >= 3)
                {
                    reason = "Requires valid corridor zone (0..2)";
                    return false;
                }
            }
            return true;
        }

        public CommandResult Execute(IBattleCommand command)
        {
            if (command is PlayCardCommand)
                return ExecutePlayCard((PlayCardCommand)command);
            if (command is EndTurnCommand)
                return ExecuteEndTurn();
            return CommandResult.Fail("Unknown command");
        }

        private CommandResult ExecutePlayCard(PlayCardCommand cmd)
        {
            string reason;
            if (!CanPlayCard(cmd.CardInstanceId, cmd.TargetEnemyId, cmd.TargetZoneIndex, out reason))
                return CommandResult.Fail(reason);

            // Snapshot BEFORE mutation for single-step Undo
            BattleState snapshot = _state.Clone();
            bool hiddenInfoRevealed = false;
            var result = new CommandResult { Success = true };
            var events = result.Events;

            CardInstance ci = _state.Deck.FindInHand(cmd.CardInstanceId);
            CardDefinition def = _catalog.GetCard(ci.CardId);
            EnemyInstance targetEnemy = def.NeedsEnemyTarget() ? _state.FindEnemy(cmd.TargetEnemyId) : null;
            int targetZone = def.NeedsZoneTarget()
                ? cmd.TargetZoneIndex
                : (targetEnemy != null ? targetEnemy.ZoneIndex : 0);

            int apSpent = GetEffectiveCardCost(ci);
            _state.Player.Ap -= apSpent;
            bool firstCorridorCard = def.Category == CardCategory.Corridor &&
                                     _state.Player.CorridorCardsPlayedThisTurn == 0 &&
                                     _state.Player.HasCore("core_twin_crystal");
            if (def.Category == CardCategory.Corridor)
                _state.Player.CorridorCardsPlayedThisTurn++;
            if (firstCorridorCard)
            {
                _state.Player.WardAmount += 3;
                _state.Player.WardElement = def.Element;
                events.Add(new WardGainedEvent { Amount = 3, Element = def.Element, NewTotalWard = _state.Player.WardAmount });
            }

            // Remove card from hand immediately so self-draws don't collide with MaxHandSize
            _state.Deck.Hand.Remove(ci);
            events.Add(new CardPlayedEvent
            {
                CardInstanceId = ci.InstanceId,
                CardId = ci.CardId,
                ApSpent = apSpent,
                TargetEnemyId = targetEnemy != null ? targetEnemy.RuntimeId : -1,
                TargetZoneIndex = targetZone
            });

            // Check Echo Queue Resonance BEFORE resolving effects so PureOverdrive/HarmonicFinale can empower THIS play!
            bool harmonicRepeat = false;
            if (def.Element != ElementType.None)
            {
                ResonanceType res = PushEchoElement(def.Element, events, ref hiddenInfoRevealed);
                if (res == ResonanceType.HarmonicFinale)
                    harmonicRepeat = true;
            }

            // Track whether direct hit on primary target was evaded by Gale
            bool primaryEvaded = false;
            var effects = def.GetEffects(ci.Upgraded);
            for (int i = 0; i < effects.Count; i++)
            {
                if (_state.Phase == BattlePhase.Defeat || _state.Phase == BattlePhase.Victory) break; // Battle ended - short-circuit!

                EffectSpec fx = effects[i];
                ResolveEffect(fx, def.Element, targetEnemy, targetZone, harmonicRepeat, ref primaryEvaded, ref hiddenInfoRevealed, events);

                if (_state.Player.Hp <= 0)
                {
                    TriggerPlayerDefeat(events);
                    break;
                }
            }

            // Move played card to Exhaust or Discard
            if (def.GetExhaust(ci.Upgraded))
            {
                _state.Deck.ExhaustPile.Add(ci);
                // Core: Ash Furnace grants +4 Max HP and heals 4 when exhausting a card
                if (_state.Player.HasCore("core_ash_furnace") && _state.Phase != BattlePhase.Defeat)
                {
                    _state.Player.MaxHp += 4;
                    _state.Player.Hp += 4;
                    events.Add(new PlayerHealedEvent { Amount = 4, ActualHealed = 4, NewHp = _state.Player.Hp });
                }
            }
            else
            {
                ci.RetainedThisTurn = false;
                ci.CostDeltaThisTurn = 0;
                _state.Deck.DiscardPile.Add(ci);
            }

            // Check Victory (only if player is still alive!)
            if (_state.Phase != BattlePhase.Defeat && _state.AllEnemiesDead())
            {
                _state.Phase = BattlePhase.Victory;
                events.Add(new BattleEndedEvent
                {
                    Victory = true,
                    TurnsTaken = _state.Turn,
                    RemainingPlayerHp = _state.Player.Hp
                });
            }

            // Update Undo availability
            if (_state.Phase == BattlePhase.PlayerTurn && !hiddenInfoRevealed)
            {
                _undoSnapshot = snapshot;
                _canUndo = true;
            }
            else
            {
                _undoSnapshot = null;
                _canUndo = false;
            }
            result.CanUndo = _canUndo;
            return result;
        }

        private void ResolveEffect(
            EffectSpec fx,
            ElementType cardElement,
            EnemyInstance targetEnemy,
            int targetZone,
            bool harmonicRepeat,
            ref bool primaryEvaded,
            ref bool hiddenInfoRevealed,
            List<IBattleEvent> events)
        {
            ElementType el = fx.Element != ElementType.None ? fx.Element : cardElement;

            switch (fx.Kind)
            {
                case EffectKind.Damage:
                {
                    var targets = ResolveDamageTargets(fx, targetEnemy, targetZone);
                    for (int i = 0; i < targets.Count; i++)
                    {
                        EnemyInstance t = targets[i];
                        if (!t.IsAlive) continue;
                        bool evaded;
                        int dealt = _chemistry.ApplyDamage(_state, t, fx.Amount, el, true, false, "card", events, out evaded);
                        if (t == targetEnemy && evaded) primaryEvaded = true;

                        // Thunder Static passive: reflect damage to player if hit and still alive
                        if (!evaded && dealt > 0 && t.IsAlive && t.Passive == EnemyPassiveKind.Static && t.PassiveValue > 0)
                        {
                            HitPlayer(t.RuntimeId, t.PassiveValue, false, false, events);
                            if (_state.Player.Hp <= 0) return;
                        }
                    }
                    break;
                }

                case EffectKind.ApplyMark:
                {
                    if (fx.RequireFrontZoneBonus)
                    {
                        // Conditional: e.g. Frost Ward applies Chill to first alive enemy in Zone 0
                        var front = _state.GetAliveEnemiesInZone(0);
                        if (front.Count > 0)
                            _chemistry.ApplyMark(_state, front[0], fx.Mark, fx.Amount, events);
                        break;
                    }

                    var targets = ResolveDamageTargets(fx, targetEnemy, targetZone);
                    for (int i = 0; i < targets.Count; i++)
                    {
                        EnemyInstance t = targets[i];
                        if (!t.IsAlive) continue;
                        if (t == targetEnemy && primaryEvaded) continue; // Gale evade blocks mark!
                        _chemistry.ApplyMark(_state, t, fx.Mark, fx.Amount, events);
                    }
                    break;
                }

                case EffectKind.DetonateMarks:
                {
                    if (targetEnemy != null && !primaryEvaded)
                    {
                        if (targetEnemy.IsAlive)
                        {
                            _chemistry.DetonateAndConduct(_state, targetEnemy, el, fx.ConductionFullDamage, 1.0f, events);
                            if (harmonicRepeat && targetEnemy.IsAlive)
                            {
                                _chemistry.DetonateAndConduct(_state, targetEnemy, el, fx.ConductionFullDamage, 0.5f, events);
                            }
                        }
                        else
                        {
                            // Even if the direct bolt slew the primary enemy, the elemental strike still conducts across Wet/Charged/Scorched/Toxic floor!
                            _chemistry.TryZoneConduction(_state, targetEnemy, el, fx.ConductionFullDamage, 1.0f, events);
                        }
                        // Core: Tuning Fork pushes Thunder echo on conduction (checked via recent events)
                        if (_state.Player.HasCore("core_tuning_fork") && HasEventOfType<ConductionEvent>(events))
                        {
                            PushEchoElement(ElementType.Thunder, events, ref hiddenInfoRevealed);
                        }
                    }
                    break;
                }

                case EffectKind.GainWard:
                {
                    _state.Player.WardAmount += fx.Amount;
                    _state.Player.WardElement = el;
                    events.Add(new WardGainedEvent
                    {
                        Amount = fx.Amount,
                        Element = el,
                        NewTotalWard = _state.Player.WardAmount
                    });
                    break;
                }

                case EffectKind.HealPlayer:
                {
                    int before = _state.Player.Hp;
                    _state.Player.Hp = Math.Min(_state.Player.MaxHp, _state.Player.Hp + fx.Amount);
                    events.Add(new PlayerHealedEvent
                    {
                        Amount = fx.Amount,
                        ActualHealed = _state.Player.Hp - before,
                        NewHp = _state.Player.Hp
                    });
                    break;
                }

                case EffectKind.PushPull:
                {
                    if (targetEnemy != null && targetEnemy.IsAlive && !primaryEvaded)
                    {
                        int delta = fx.Amount;
                        // Core: Reversal Hourglass flips push/pull on turns 1-3
                        bool reversed = _state.Player.HasCore("core_reversal_hourglass") && _state.Turn <= 3;
                        if (reversed) delta = -delta;

                        // Frost terrain adds +1 slide distance
                        if (_state.Zones[targetEnemy.ZoneIndex].Terrain == ZoneTerrain.Frost)
                            delta += Math.Sign(delta);

                        MoveEnemy(targetEnemy, delta, reversed ? 2 : 1, events);
                    }
                    break;
                }

                case EffectKind.InfuseZone:
                {
                    _chemistry.InfuseZone(_state, targetZone, fx.Terrain, fx.Duration, events);
                    break;
                }

                case EffectKind.ShiftAllTerrainsRight:
                {
                    // Spread terrains rightward (Zone 1 -> Zone 2, Zone 0 -> Zone 1)
                    if (_state.Zones[1].Terrain != ZoneTerrain.Neutral)
                        _chemistry.InfuseZone(_state, 2, _state.Zones[1].Terrain, Math.Max(2, _state.Zones[1].RemainingTurns), events);
                    if (_state.Zones[0].Terrain != ZoneTerrain.Neutral)
                        _chemistry.InfuseZone(_state, 1, _state.Zones[0].Terrain, Math.Max(2, _state.Zones[0].RemainingTurns), events);
                    break;
                }

                case EffectKind.DoubleMark:
                {
                    if (targetEnemy != null && targetEnemy.IsAlive)
                    {
                        int cur = targetEnemy.GetMark(fx.Mark);
                        int add = cur + (targetEnemy.ZoneIndex == 0 ? fx.FrontZoneBonusAmount : 0);
                        if (add > 0) _chemistry.ApplyMark(_state, targetEnemy, fx.Mark, add, events);
                    }
                    break;
                }

                case EffectKind.TriggerPoisonNow:
                {
                    if (targetEnemy != null && targetEnemy.IsAlive)
                    {
                        if (fx.Amount > 0) _chemistry.ApplyMark(_state, targetEnemy, MarkType.Poison, fx.Amount, events);
                        int stacks = targetEnemy.GetMark(MarkType.Poison);
                        if (stacks > 0 && targetEnemy.IsAlive)
                        {
                            bool ev;
                            _chemistry.ApplyDamage(_state, targetEnemy, stacks * 4, ElementType.Poison, false, true, "poison_burst", events, out ev);
                        }
                    }
                    break;
                }

                case EffectKind.ShredArmor:
                {
                    var targets = ResolveDamageTargets(fx, targetEnemy, targetZone);
                    for (int i = 0; i < targets.Count; i++)
                    {
                        if (targets[i].IsAlive)
                            targets[i].Armor = Math.Max(0, targets[i].Armor - fx.Amount);
                    }
                    break;
                }

                case EffectKind.GainAp:
                {
                    _state.Player.Ap += fx.Amount;
                    break;
                }

                case EffectKind.DrawCard:
                {
                    DrawCardsToHand(fx.Amount, events);
                    hiddenInfoRevealed = true;
                    break;
                }

                case EffectKind.RetainRandomHandCard:
                {
                    if (_state.Deck.Hand.Count > 0)
                    {
                        _state.Deck.Hand[0].RetainedThisTurn = true;
                    }
                    break;
                }

                case EffectKind.DuplicateLastEcho:
                {
                    if (_state.Echo.Slots.Count > 0)
                    {
                        ElementType last = _state.Echo.Slots[_state.Echo.Slots.Count - 1];
                        PushEchoElement(last, events, ref hiddenInfoRevealed);
                    }
                    break;
                }

                case EffectKind.CleansePlayer:
                {
                    _state.Player.DrawPenaltyNextTurn = 0;
                    break;
                }

                case EffectKind.AddCardToDiscard:
                {
                    for (int c = 0; c < fx.Amount; c++)
                    {
                        _state.Deck.DiscardPile.Add(new CardInstance
                        {
                            InstanceId = _state.NextCardInstanceId++,
                            CardId = fx.CardIdArg
                        });
                    }
                    break;
                }

                case EffectKind.IceFireClashDraw:
                {
                    if (targetEnemy != null && targetEnemy.IsAlive && targetEnemy.GetMark(MarkType.Burn) > 0)
                    {
                        _chemistry.TriggerMistClash(_state, targetEnemy, events);
                        DrawCardsToHand(fx.Amount, events);
                        hiddenInfoRevealed = true;
                    }
                    break;
                }
            }
        }

        private List<EnemyInstance> ResolveDamageTargets(EffectSpec fx, EnemyInstance primary, int targetZone)
        {
            if (fx.TargetAllEnemies) return _state.GetAliveEnemies();
            if (fx.TargetAllInZone) return _state.GetAliveEnemiesInZone(targetZone);
            var list = new List<EnemyInstance>();
            if (primary != null && primary.IsAlive) list.Add(primary);
            return list;
        }

        /// <summary>Moves enemy across the 3 corridor zones, resolving collision & spatial intent disruption!</summary>
        private void MoveEnemy(EnemyInstance e, int delta, int collisionMult, List<IBattleEvent> events)
        {
            if (e == null || !e.IsAlive || delta == 0) return;
            int fromZone = e.ZoneIndex;
            int desiredZone = fromZone + delta;
            int clampedZone = Math.Max(0, Math.Min(2, desiredZone));
            bool wallCollision = desiredZone != clampedZone;
            bool crowdCollision = false;

            if (clampedZone != fromZone)
            {
                var occupants = _state.GetAliveEnemiesInZone(clampedZone);
                if (occupants.Count >= CorridorZoneState.MaxCapacity)
                {
                    crowdCollision = true;
                    clampedZone = fromZone;
                }
            }

            e.ZoneIndex = clampedZone;

            // Pulling a RangedCaster into Zone 0 exposes them (+25% Vulnerable for 2 turns)!
            bool intentDisrupted = false;
            IntentKind oldKind = e.CurrentIntent != null ? e.CurrentIntent.Kind : IntentKind.MeleeStrike;
            if (e.Archetype == EnemyArchetype.RangedCaster && clampedZone == 0 && fromZone > 0)
            {
                e.VulnerableTurns = Math.Max(e.VulnerableTurns, 2);
                intentDisrupted = true;
            }
            if (e.Archetype == EnemyArchetype.MeleeBruiser && clampedZone > 0 && fromZone == 0)
            {
                intentDisrupted = true;
            }

            int collisionDmg = 0;
            if (wallCollision || crowdCollision)
            {
                int rawCol = (6 + (e.GetMark(MarkType.OffBalance) > 0 ? 6 : 0)) * collisionMult;
                bool ev;
                collisionDmg = _chemistry.ApplyDamage(_state, e, rawCol, ElementType.Wind, false, false, "collision", events, out ev);
            }

            // Entering Toxic terrain inflicts 1 Poison
            if (e.IsAlive && clampedZone != fromZone && _state.Zones[clampedZone].Terrain == ZoneTerrain.Toxic)
            {
                _chemistry.ApplyMark(_state, e, MarkType.Poison, 1, events);
            }

            // Staff passive: Miasma Lantern poisons first enemy moved each turn
            if (e.IsAlive && !_state.Player.MovedEnemyThisTurn && _state.Player.StaffId == "staff_miasma_lantern")
            {
                _state.Player.MovedEnemyThisTurn = true;
                _chemistry.ApplyMark(_state, e, MarkType.Poison, 1, events);
            }

            // Recompute spatial intent immediately!
            if (e.IsAlive)
            {
                e.CurrentIntent = SpatialIntentResolver.ComputeIntent(_state, e);
                if (e.CurrentIntent != null && e.CurrentIntent.Kind != oldKind)
                {
                    intentDisrupted = true;
                    events.Add(new EnemyIntentChangedEvent
                    {
                        EnemyId = e.RuntimeId,
                        NewIntentKind = e.CurrentIntent.Kind,
                        ProjectedDamage = e.CurrentIntent.Damage,
                        Label = e.CurrentIntent.Label
                    });
                }
            }

            events.Add(new ActorMovedEvent
            {
                EnemyId = e.RuntimeId,
                FromZone = fromZone,
                ToZone = clampedZone,
                CollisionDamage = collisionDmg,
                IntentDisrupted = intentDisrupted
            });
        }

        private ResonanceType PushEchoElement(ElementType el, List<IBattleEvent> events, ref bool hiddenInfoRevealed)
        {
            if (el == ElementType.None) return ResonanceType.None;
            _state.Echo.Slots.Add(el);
            events.Add(new EchoUpdatedEvent { Slots = new List<ElementType>(_state.Echo.Slots) });

            if (_state.Echo.Slots.Count < EchoQueueState.Capacity)
                return ResonanceType.None;

            ElementType a = _state.Echo.Slots[0];
            ElementType b = _state.Echo.Slots[1];
            ElementType c = _state.Echo.Slots[2];
            _state.Echo.Slots.Clear();

            // 1. Pure Overdrive (3 identical)
            if (a == b && b == c)
            {
                _state.Echo.PureOverdriveElement = a;
                _state.Echo.PureOverdriveBonusPct = 50;
                ZoneTerrain zt = ElementToTerrain(a);
                if (zt != ZoneTerrain.Neutral)
                    _chemistry.InfuseZone(_state, 0, zt, 2, events);

                events.Add(new EchoResonanceEvent
                {
                    Type = ResonanceType.PureOverdrive,
                    PureElement = a,
                    Summary = "纯粹超频：前廊浸染 + 本回合伤害 +50%"
                });
                return ResonanceType.PureOverdrive;
            }

            // 2. Flow Echo (3 distinct)
            if (a != b && b != c && a != c)
            {
                _state.Player.Ap += 1;
                DrawCardsToHand(1, events);
                hiddenInfoRevealed = true;

                // Staff passive: Radiant Astrolabe heals 5 on Flow Echo
                if (_state.Player.StaffId == "staff_radiant_astrolabe")
                {
                    int before = _state.Player.Hp;
                    _state.Player.Hp = Math.Min(_state.Player.MaxHp, _state.Player.Hp + 5);
                    events.Add(new PlayerHealedEvent { Amount = 5, ActualHealed = _state.Player.Hp - before, NewHp = _state.Player.Hp });
                }

                events.Add(new EchoResonanceEvent
                {
                    Type = ResonanceType.FlowEcho,
                    PureElement = ElementType.None,
                    Summary = "流转回响：+1 AP，抽 1 张牌"
                });
                return ResonanceType.FlowEcho;
            }

            // 3. Harmonic Finale (2 source + 1 trigger Thunder/Wind)
            if ((c == ElementType.Thunder || c == ElementType.Wind) &&
                (a != ElementType.Thunder && a != ElementType.Wind) &&
                (b != ElementType.Thunder && b != ElementType.Wind))
            {
                events.Add(new EchoResonanceEvent
                {
                    Type = ResonanceType.HarmonicFinale,
                    PureElement = c,
                    Summary = "共振终结：本次引爆额外触发 1 次（50% 威力）"
                });
                return ResonanceType.HarmonicFinale;
            }

            // Otherwise keep last element as carryover spark
            _state.Echo.Slots.Add(c);
            events.Add(new EchoUpdatedEvent { Slots = new List<ElementType>(_state.Echo.Slots) });
            return ResonanceType.None;
        }

        private CommandResult ExecuteEndTurn()
        {
            if (_state == null || _state.Phase != BattlePhase.PlayerTurn)
                return CommandResult.Fail("Not player turn");

            _undoSnapshot = null;
            _canUndo = false;
            _state.Phase = BattlePhase.EnemyTurn;

            var result = new CommandResult { Success = true, CanUndo = false };
            var events = result.Events;

            // 1. Player end-of-turn hooks: Wind Ward bonus draw + Curse held penalty + discard non-retained hand
            if (_state.Player.WardAmount > 0 && _state.Player.WardElement == ElementType.Wind)
            {
                _state.Player.ExtraDrawNextTurn += 1;
            }

            var kept = new List<CardInstance>();
            for (int i = 0; i < _state.Deck.Hand.Count; i++)
            {
                CardInstance ci = _state.Deck.Hand[i];
                CardDefinition cdef = _catalog.GetCard(ci.CardId);
                if (cdef != null && cdef.CurseDrawPenaltyIfHeld)
                {
                    _state.Player.DrawPenaltyNextTurn += 1;
                }
                if (ci.RetainedThisTurn)
                {
                    ci.RetainedThisTurn = false;
                    kept.Add(ci);
                }
                else
                {
                    ci.CostDeltaThisTurn = 0;
                    _state.Deck.DiscardPile.Add(ci);
                }
            }
            _state.Deck.Hand = kept;

            // 2. Settle DoTs FIRST, THEN decrement mark durations (fixes v0.08 off-by-one!)
            var alive = _state.GetAliveEnemies();
            for (int i = 0; i < alive.Count; i++)
            {
                EnemyInstance e = alive[i];
                SettleEnemyDotsAndTick(e, events);
            }

            if (_state.AllEnemiesDead())
            {
                _state.Phase = BattlePhase.Victory;
                events.Add(new BattleEndedEvent { Victory = true, TurnsTaken = _state.Turn, RemainingPlayerHp = _state.Player.Hp });
                return result;
            }

            // 3. Execute each living enemy's spatial intent
            alive = _state.GetAliveEnemies();
            for (int i = 0; i < alive.Count; i++)
            {
                EnemyInstance e = alive[i];
                if (!e.IsAlive) continue;

                // Charged zone shocks enemy before acting
                if (_state.Zones[e.ZoneIndex].Terrain == ZoneTerrain.Charged)
                {
                    bool ev;
                    _chemistry.ApplyDamage(_state, e, 3, ElementType.Thunder, false, false, "zone_charged", events, out ev);
                    if (!e.IsAlive) continue;
                }

                ExecuteEnemyAction(e, events);
                if (_state.Phase == BattlePhase.Defeat) return result;
            }

            // 4. Tick corridor zone terrain durations
            for (int z = 0; z < 3; z++)
            {
                if (_state.Zones[z].Terrain != ZoneTerrain.Neutral)
                {
                    _state.Zones[z].RemainingTurns--;
                    if (_state.Zones[z].RemainingTurns <= 0)
                    {
                        ZoneTerrain old = _state.Zones[z].Terrain;
                        _state.Zones[z].Terrain = ZoneTerrain.Neutral;
                        events.Add(new ZoneInfusedEvent { ZoneIndex = z, OldTerrain = old, NewTerrain = ZoneTerrain.Neutral, Duration = 0 });
                    }
                }
            }

            if (_state.AllEnemiesDead())
            {
                _state.Phase = BattlePhase.Victory;
                events.Add(new BattleEndedEvent { Victory = true, TurnsTaken = _state.Turn, RemainingPlayerHp = _state.Player.Hp });
                return result;
            }

            // 5. Begin next player turn
            BeginPlayerTurn(events);
            return result;
        }

        private void SettleEnemyDotsAndTick(EnemyInstance e, List<IBattleEvent> events)
        {
            if (!e.IsAlive) return;

            // Burn: stacks * 3, then decays by 1
            int burn = e.GetMark(MarkType.Burn);
            if (burn > 0)
            {
                bool ev;
                _chemistry.ApplyDamage(_state, e, burn * 3, ElementType.Fire, false, true, "dot_burn", events, out ev);
                if (e.IsAlive) e.SetMark(MarkType.Burn, burn - 1);
            }

            // Scorched terrain end-of-turn 4 burn damage
            if (e.IsAlive && _state.Zones[e.ZoneIndex].Terrain == ZoneTerrain.Scorched)
            {
                bool ev;
                _chemistry.ApplyDamage(_state, e, 4, ElementType.Fire, false, false, "zone_scorched", events, out ev);
            }

            // Poison: stacks * 4 (does not decay)
            int poison = e.GetMark(MarkType.Poison);
            if (e.IsAlive && poison > 0)
            {
                bool ev;
                _chemistry.ApplyDamage(_state, e, poison * 4, ElementType.Poison, false, true, "dot_poison", events, out ev);
            }

            // Toxic terrain inflicts 1 Poison at end of turn
            if (e.IsAlive && _state.Zones[e.ZoneIndex].Terrain == ZoneTerrain.Toxic)
            {
                _chemistry.ApplyMark(_state, e, MarkType.Poison, 1, events);
            }

            if (!e.IsAlive) return;

            // Decrement duration-based marks & status timers AFTER DoT settlement
            DecrementMark(e, MarkType.Shock);
            DecrementMark(e, MarkType.OffBalance);
            DecrementMark(e, MarkType.Sanctify);
            if (e.VulnerableTurns > 0) e.VulnerableTurns--;
            if (e.AccuracyDownTurns > 0) e.AccuracyDownTurns--;
            if (e.FreezeImmuneTurns > 0) e.FreezeImmuneTurns--;
        }

        private void ExecuteEnemyAction(EnemyInstance e, List<IBattleEvent> events)
        {
            if (e.StunnedTurns > 0)
            {
                e.StunnedTurns--;
                events.Add(new EnemyActionEvent { EnemyId = e.RuntimeId, Kind = IntentKind.Staggered, Value = 0, Label = "冻结跳过" });
                e.AtkDebuffThisTurn = 0;
                return;
            }

            EnemyIntentSpec intent = e.CurrentIntent ?? SpatialIntentResolver.ComputeIntent(_state, e);
            e.SpecialTimer++;
            if (intent.Kind == e.SpecialKind && e.SpecialTimer >= e.SpecialInterval)
                e.SpecialTimer = 0;

            events.Add(new EnemyActionEvent { EnemyId = e.RuntimeId, Kind = intent.Kind, Value = intent.Damage > 0 ? intent.Damage : intent.SecondaryValue, Label = intent.Label });

            switch (intent.Kind)
            {
                case IntentKind.MeleeStrike:
                    HitPlayer(e.RuntimeId, intent.Damage, false, true, events);
                    break;

                case IntentKind.RangedCast:
                    HitPlayer(e.RuntimeId, intent.Damage, false, false, events);
                    break;

                case IntentKind.HeavyCharge:
                    HitPlayer(e.RuntimeId, intent.Damage, true, e.ZoneIndex == 0, events);
                    break;

                case IntentKind.MultiStrike:
                    for (int h = 0; h < Math.Max(1, intent.Hits); h++)
                    {
                        HitPlayer(e.RuntimeId, intent.Damage, false, e.ZoneIndex == 0, events);
                        if (_state.Phase == BattlePhase.Defeat) return; // Stop immediately on death!
                    }
                    break;

                case IntentKind.AdvanceStrike:
                    HitPlayer(e.RuntimeId, intent.Damage, false, true, events);
                    if (_state.Phase == BattlePhase.Defeat) return;
                    // Bruiser steps left toward Zone 0; disrupted Caster steps right toward Zone 1
                    int step = intent.SecondaryValue > 0 ? 1 : -1;
                    MoveEnemy(e, step, 1, events);
                    break;

                case IntentKind.Fortify:
                    e.Armor += intent.SecondaryValue;
                    break;

                case IntentKind.HealSelf:
                    e.Hp = Math.Min(e.MaxHp, e.Hp + intent.SecondaryValue);
                    break;

                case IntentKind.HealAllies:
                {
                    var allies = _state.GetAliveEnemies();
                    for (int i = 0; i < allies.Count; i++)
                        allies[i].Hp = Math.Min(allies[i].MaxHp, allies[i].Hp + intent.SecondaryValue);
                    break;
                }

                case IntentKind.BuffAttack:
                    e.Attack += intent.SecondaryValue;
                    break;

                case IntentKind.InfuseZone:
                    HitPlayer(e.RuntimeId, intent.Damage, true, false, events);
                    if (_state.Phase == BattlePhase.Defeat) return;
                    _chemistry.InfuseZone(_state, intent.InfuseZoneIndex >= 0 ? intent.InfuseZoneIndex : e.ZoneIndex, intent.InfuseTerrain, intent.InfuseDuration, events);
                    break;
            }

            e.AtkDebuffThisTurn = 0;
            if (!e.IsAlive || _state.Phase == BattlePhase.Defeat) return;

            // After-act faction passives
            switch (e.Passive)
            {
                case EnemyPassiveKind.Ember:
                    if (e.PassiveValue > 0 && e.Attack < e.BaseAttack + 10)
                        e.Attack = Math.Min(e.BaseAttack + 10, e.Attack + e.PassiveValue);
                    break;
                case EnemyPassiveKind.Tide:
                    if (e.PassiveValue > 0 && e.Hp < e.MaxHp * 0.6f)
                    {
                        int heal = Math.Max(1, e.MaxHp * e.PassiveValue / 100);
                        e.Hp = Math.Min(e.MaxHp, e.Hp + heal);
                    }
                    break;
                case EnemyPassiveKind.Bulwark:
                    if (e.PassiveValue > 0 && e.Armor < e.MaxHp / 2)
                        e.Armor = Math.Min(e.MaxHp / 2, e.Armor + e.PassiveValue);
                    break;
            }
        }

        private void HitPlayer(int sourceEnemyId, int dmg, bool heavy, bool isMelee, List<IBattleEvent> events)
        {
            if (dmg <= 0 || _state.Phase == BattlePhase.Defeat) return;

            int wardBefore = _state.Player.WardAmount;
            int absorbed = Math.Min(_state.Player.WardAmount, dmg);
            _state.Player.WardAmount -= absorbed;
            int hpLost = dmg - absorbed;
            bool wardBroken = wardBefore > 0 && _state.Player.WardAmount == 0;

            _state.Player.Hp -= hpLost;
            if (_state.Player.Hp < 0) _state.Player.Hp = 0;

            events.Add(new PlayerHitEvent
            {
                SourceEnemyId = sourceEnemyId,
                RawDamage = dmg,
                WardAbsorbed = absorbed,
                HpLost = hpLost,
                Heavy = heavy,
                WardBroken = wardBroken
            });

            // Core: Mirror Shard reflects the first HP-damaging hit of each battle
            if (hpLost > 0 && _state.Player.Hp > 0 && _state.Player.ReflectDamage > 0 && !_state.Player.ReflectUsed)
            {
                EnemyInstance reflected = _state.FindEnemy(sourceEnemyId);
                if (reflected != null && reflected.IsAlive)
                {
                    _state.Player.ReflectUsed = true;
                    bool ignored;
                    _chemistry.ApplyDamage(_state, reflected, _state.Player.ReflectDamage, ElementType.None,
                        false, true, "core_reflect", events, out ignored);
                    if (_state.AllEnemiesDead())
                    {
                        _state.Phase = BattlePhase.Victory;
                        events.Add(new BattleEndedEvent { Victory = true, TurnsTaken = _state.Turn, RemainingPlayerHp = _state.Player.Hp });
                    }
                }
            }

            // Elemental Ward Counter-Effects (only if player survived!)
            if (_state.Player.Hp > 0 && absorbed > 0)
            {
                EnemyInstance attacker = _state.FindEnemy(sourceEnemyId);
                if (_state.Player.WardElement == ElementType.Fire && isMelee && attacker != null && attacker.IsAlive)
                {
                    _chemistry.ApplyMark(_state, attacker, MarkType.Burn, 2, events);
                }
                else if (_state.Player.WardElement == ElementType.Ice && attacker != null && attacker.IsAlive)
                {
                    attacker.AtkDebuffThisTurn += 2;
                }
                else if (_state.Player.WardElement == ElementType.Light && wardBroken)
                {
                    int before = _state.Player.Hp;
                    _state.Player.Hp = Math.Min(_state.Player.MaxHp, _state.Player.Hp + 6);
                    events.Add(new PlayerHealedEvent { Amount = 6, ActualHealed = _state.Player.Hp - before, NewHp = _state.Player.Hp });
                }
            }

            if (_state.Player.Hp <= 0)
            {
                TriggerPlayerDefeat(events);
            }
        }

        private void TriggerPlayerDefeat(List<IBattleEvent> events)
        {
            if (_state.Phase == BattlePhase.Defeat || _state.Phase == BattlePhase.Victory) return;

            // 同归于尽判定：若玩家致死的这一击同时清空了所有敌人（例如反伤 /
            // 自伤卡击杀关底领主），按"已击败全部敌人"处理，避免打赢 Boss 却
            // 被误判为战败、从而错过层间天赋与下一层入口。
            if (_state.AllEnemiesDead())
            {
                _state.Player.Hp = 1;
                _state.Phase = BattlePhase.Victory;
                events.Add(new BattleEndedEvent { Victory = true, TurnsTaken = _state.Turn, RemainingPlayerHp = 1 });
                return;
            }

            _state.Player.Hp = 0;
            _state.Phase = BattlePhase.Defeat;
            events.Add(new BattleEndedEvent { Victory = false, TurnsTaken = _state.Turn, RemainingPlayerHp = 0 });
        }

        private void BeginPlayerTurn(List<IBattleEvent> events)
        {
            _state.Turn++;
            _state.Phase = BattlePhase.PlayerTurn;
            _state.Player.Ap = _state.Player.MaxAp;
            _state.Player.MovedEnemyThisTurn = false;
            _state.Player.CorridorCardsPlayedThisTurn = 0;

            // Elemental Ward decays by 50% at start of player turn (floor)
            _state.Player.WardAmount = _state.Player.WardAmount / 2;
            if (_state.Player.WardAmount == 0) _state.Player.WardElement = ElementType.None;

            // Core: Starflow Gear grants steady ward each turn
            if (_state.Player.HasCore("core_starflow_gear"))
            {
                _state.Player.WardAmount += 3;
                _state.Player.WardElement = ElementType.Light;
                events.Add(new WardGainedEvent { Amount = 3, Element = ElementType.Light, NewTotalWard = _state.Player.WardAmount });
            }

            // Reset turn-scoped Pure Overdrive bonus; carry over at most 1 echo spark across turns
            _state.Echo.PureOverdriveElement = ElementType.None;
            _state.Echo.PureOverdriveBonusPct = 0;
            if (_state.Echo.Slots.Count > 1)
            {
                ElementType carry = _state.Echo.Slots[_state.Echo.Slots.Count - 1];
                _state.Echo.Slots.Clear();
                _state.Echo.Slots.Add(carry);
            }

            events.Add(new TurnStartedEvent
            {
                Turn = _state.Turn,
                PlayerAp = _state.Player.Ap,
                RetainedWard = _state.Player.WardAmount
            });

            // Recompute every living enemy's spatial intent for this turn
            var alive = _state.GetAliveEnemies();
            for (int i = 0; i < alive.Count; i++)
            {
                EnemyInstance e = alive[i];
                e.CurrentIntent = SpatialIntentResolver.ComputeIntent(_state, e);
                events.Add(new EnemyIntentChangedEvent
                {
                    EnemyId = e.RuntimeId,
                    NewIntentKind = e.CurrentIntent.Kind,
                    ProjectedDamage = e.CurrentIntent.Damage,
                    Label = e.CurrentIntent.Label
                });
            }

            int drawCount = Math.Max(1, _state.Player.BaseDrawPerTurn + _state.Player.ExtraDrawNextTurn - _state.Player.DrawPenaltyNextTurn);
            _state.Player.ExtraDrawNextTurn = 0;
            _state.Player.DrawPenaltyNextTurn = 0;
            DrawCardsToHand(drawCount, events);

            // Core: Timekeeper provides a safety draw on low-hand turns
            if (_state.Player.LowHandDraw && _state.Deck.Hand.Count < 4)
                DrawCardsToHand(1, events);
        }

        private void DrawCardsToHand(int count, List<IBattleEvent> events)
        {
            bool reshuffled;
            var drawn = _state.Deck.Draw(count, _state.Rng, out reshuffled);
            for (int i = 0; i < drawn.Count; i++)
            {
                events.Add(new CardDrawnEvent
                {
                    CardInstanceId = drawn[i].InstanceId,
                    CardId = drawn[i].CardId,
                    ReshuffledDiscard = reshuffled && i == 0
                });
            }
        }

        private int FindZoneWithCapacity(int preferred)
        {
            if (_state.GetAliveEnemiesInZone(preferred).Count < CorridorZoneState.MaxCapacity)
                return preferred;
            for (int z = 0; z < 3; z++)
            {
                if (_state.GetAliveEnemiesInZone(z).Count < CorridorZoneState.MaxCapacity)
                    return z;
            }
            return preferred;
        }

        private static void DecrementMark(EnemyInstance e, MarkType mark)
        {
            int cur = e.GetMark(mark);
            if (cur > 0) e.SetMark(mark, cur - 1);
        }

        private static ZoneTerrain ElementToTerrain(ElementType el)
        {
            switch (el)
            {
                case ElementType.Fire: return ZoneTerrain.Scorched;
                case ElementType.Ice: return ZoneTerrain.Frost;
                case ElementType.Poison: return ZoneTerrain.Toxic;
                case ElementType.Thunder: return ZoneTerrain.Charged;
                default: return ZoneTerrain.Neutral;
            }
        }

        private static bool HasEventOfType<T>(List<IBattleEvent> events) where T : IBattleEvent
        {
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i] is T) return true;
            }
            return false;
        }
    }
}
