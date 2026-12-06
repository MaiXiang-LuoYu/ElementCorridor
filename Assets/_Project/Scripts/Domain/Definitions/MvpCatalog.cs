// ============================================================
// MvpCatalog.cs -- Complete Pure-C# MVP Content Registry
// 4 Archetype Staffs, 24 MVP Cards (+ upgrades), 2 Curses,
// 7 Corridor Cores, 15 Enemies + 6 Bosses across 6 Acts (Six-Faced Corridor).
// ============================================================
using System.Collections.Generic;

namespace ElementCorridor.Domain
{
    public sealed class MvpCatalog : IGameCatalog
    {
        private readonly Dictionary<string, CardDefinition> _cards = new Dictionary<string, CardDefinition>();
        private readonly Dictionary<string, EnemyDefinition> _enemies = new Dictionary<string, EnemyDefinition>();
        private readonly Dictionary<string, StaffDefinition> _staffs = new Dictionary<string, StaffDefinition>();
        private readonly Dictionary<string, CorridorCoreDefinition> _cores = new Dictionary<string, CorridorCoreDefinition>();
        private readonly List<EncounterDefinition> _encounters = new List<EncounterDefinition>();

        public MvpCatalog()
        {
            RegisterCards();
            RegisterStaffs();
            RegisterCores();
            RegisterEnemies();
            RegisterEncounters();
        }

        public CardDefinition GetCard(string id)
        {
            CardDefinition d;
            return id != null && _cards.TryGetValue(id, out d) ? d : null;
        }

        public EnemyDefinition GetEnemy(string id)
        {
            EnemyDefinition d;
            return id != null && _enemies.TryGetValue(id, out d) ? d : null;
        }

        public StaffDefinition GetStaff(string id)
        {
            StaffDefinition d;
            return id != null && _staffs.TryGetValue(id, out d) ? d : null;
        }

        public CorridorCoreDefinition GetCore(string id)
        {
            CorridorCoreDefinition d;
            return id != null && _cores.TryGetValue(id, out d) ? d : null;
        }

        public IList<CorridorCoreDefinition> GetAllCores()
        {
            return new List<CorridorCoreDefinition>(_cores.Values);
        }

        public IList<StaffDefinition> GetAllStaffs()
        {
            return new List<StaffDefinition>(_staffs.Values);
        }

        public IList<CardDefinition> GetAllCards()
        {
            return new List<CardDefinition>(_cards.Values);
        }

        public IList<CardDefinition> GetRewardPoolCards()
        {
            var pool = new List<CardDefinition>();
            foreach (var c in _cards.Values)
            {
                if (c.Category != CardCategory.Curse) pool.Add(c);
            }
            return pool;
        }

        public IList<EncounterDefinition> GetEncountersForAct(int actIndex)
        {
            var list = new List<EncounterDefinition>();
            for (int i = 0; i < _encounters.Count; i++)
            {
                if (_encounters[i].ActIndex == actIndex) list.Add(_encounters[i]);
            }
            return list;
        }

        private void AddCard(CardDefinition c)
        {
            _cards[c.Id] = c;
        }

        private void RegisterCards()
        {
            // ===== FIRE (4) =====
            AddCard(new CardDefinition
            {
                Id = "card_fire_spark",
                DisplayName = "火星弹",
                Element = ElementType.Fire,
                Category = CardCategory.Attack,
                TargetRule = TargetRule.SingleEnemy,
                ApCost = 1,
                CoinPrice = 45,
                Description = "造成 8 伤害，施加 2 层灼烧。",
                Effects = new List<EffectSpec>
                {
                    EffectSpec.Damage(8, ElementType.Fire),
                    EffectSpec.ApplyMark(MarkType.Burn, 2)
                },
                UpgradedDescription = "造成 11 伤害，施加 3 层灼烧。",
                UpgradedEffects = new List<EffectSpec>
                {
                    EffectSpec.Damage(11, ElementType.Fire),
                    EffectSpec.ApplyMark(MarkType.Burn, 3)
                }
            });

            AddCard(new CardDefinition
            {
                Id = "card_fire_ward",
                DisplayName = "炎幕护体",
                Element = ElementType.Fire,
                Category = CardCategory.Skill,
                TargetRule = TargetRule.SelfOrNone,
                ApCost = 1,
                CoinPrice = 45,
                Description = "获得 9 点炎幕（近战受击反挂 2 灼烧）。",
                Effects = new List<EffectSpec> { EffectSpec.Ward(9, ElementType.Fire) },
                UpgradedDescription = "获得 12 点炎幕。",
                UpgradedEffects = new List<EffectSpec> { EffectSpec.Ward(12, ElementType.Fire) }
            });

            AddCard(new CardDefinition
            {
                Id = "card_fire_rift",
                DisplayName = "熔岩裂隙",
                Element = ElementType.Fire,
                Category = CardCategory.Corridor,
                TargetRule = TargetRule.CorridorZone,
                ApCost = 2,
                CoinPrice = 75,
                Description = "对目标廊段全敌造成 10 伤害，浸染为焦土(3回合)。",
                Effects = new List<EffectSpec>
                {
                    EffectSpec.Damage(10, ElementType.Fire, true),
                    EffectSpec.InfuseZone(ZoneTerrain.Scorched, 3)
                },
                UpgradedDescription = "对目标廊段全敌造成 14 伤害并挂 2 灼烧，浸染为焦土(3回合)。",
                UpgradedEffects = new List<EffectSpec>
                {
                    EffectSpec.Damage(14, ElementType.Fire, true),
                    EffectSpec.ApplyMark(MarkType.Burn, 2, true),
                    EffectSpec.InfuseZone(ZoneTerrain.Scorched, 3)
                }
            });

            AddCard(new CardDefinition
            {
                Id = "card_fire_ignite",
                DisplayName = "焚心引燃",
                Element = ElementType.Fire,
                Category = CardCategory.Skill,
                TargetRule = TargetRule.SingleEnemy,
                ApCost = 1,
                CoinPrice = 80,
                Exhaust = true,
                HasUpgradedExhaustOverride = true,
                UpgradedExhaust = false,
                Description = "目标灼烧层数翻倍（前廊额外 +2），消耗。",
                Effects = new List<EffectSpec> { EffectSpec.DoubleMark(MarkType.Burn, 2) },
                UpgradedDescription = "目标灼烧层数翻倍（前廊额外 +3）。",
                UpgradedEffects = new List<EffectSpec> { EffectSpec.DoubleMark(MarkType.Burn, 3) }
            });

            // ===== ICE (4) =====
            AddCard(new CardDefinition
            {
                Id = "card_ice_arrow",
                DisplayName = "寒霜箭",
                Element = ElementType.Ice,
                Category = CardCategory.Attack,
                TargetRule = TargetRule.SingleEnemy,
                ApCost = 1,
                CoinPrice = 45,
                Description = "造成 7 伤害，施加 1 层寒意。",
                Effects = new List<EffectSpec>
                {
                    EffectSpec.Damage(7, ElementType.Ice),
                    EffectSpec.ApplyMark(MarkType.Chill, 1)
                },
                UpgradedDescription = "造成 10 伤害，施加 1 层寒意。",
                UpgradedEffects = new List<EffectSpec>
                {
                    EffectSpec.Damage(10, ElementType.Ice),
                    EffectSpec.ApplyMark(MarkType.Chill, 1)
                }
            });

            AddCard(new CardDefinition
            {
                Id = "card_ice_ward",
                DisplayName = "霜幕护体",
                Element = ElementType.Ice,
                Category = CardCategory.Skill,
                TargetRule = TargetRule.SelfOrNone,
                ApCost = 1,
                CoinPrice = 50,
                Description = "获得 8 点霜幕；若前廊有敌，对其施加 1 层寒意。",
                Effects = new List<EffectSpec>
                {
                    EffectSpec.Ward(8, ElementType.Ice),
                    EffectSpec.ApplyMark(MarkType.Chill, 1, false, false, true)
                },
                UpgradedDescription = "获得 11 点霜幕；若前廊有敌，对其施加 1 层寒意。",
                UpgradedEffects = new List<EffectSpec>
                {
                    EffectSpec.Ward(11, ElementType.Ice),
                    EffectSpec.ApplyMark(MarkType.Chill, 1, false, false, true)
                }
            });

            AddCard(new CardDefinition
            {
                Id = "card_ice_corridor",
                DisplayName = "冰封走廊",
                Element = ElementType.Ice,
                Category = CardCategory.Corridor,
                TargetRule = TargetRule.CorridorZone,
                ApCost = 2,
                UpgradedApCost = 1,
                CoinPrice = 75,
                Description = "浸染目标廊段为霜径(3回合)，段内全敌 +1 层寒意。",
                Effects = new List<EffectSpec>
                {
                    EffectSpec.InfuseZone(ZoneTerrain.Frost, 3),
                    EffectSpec.ApplyMark(MarkType.Chill, 1, true)
                },
                UpgradedDescription = "1 AP：浸染目标廊段为霜径(3回合)，段内全敌 +1 层寒意。",
                UpgradedEffects = new List<EffectSpec>
                {
                    EffectSpec.InfuseZone(ZoneTerrain.Frost, 3),
                    EffectSpec.ApplyMark(MarkType.Chill, 1, true)
                }
            });

            AddCard(new CardDefinition
            {
                Id = "card_ice_clash",
                DisplayName = "冰火相冲",
                Element = ElementType.Ice,
                Category = CardCategory.Attack,
                TargetRule = TargetRule.SingleEnemy,
                ApCost = 1,
                CoinPrice = 70,
                Description = "造成 6 伤害；若目标带灼烧，立即触发「骤雾」并抽 1 牌。",
                Effects = new List<EffectSpec>
                {
                    EffectSpec.Damage(6, ElementType.Ice),
                    EffectSpec.IceFireClashDraw(1)
                },
                UpgradedDescription = "造成 9 伤害；若目标带灼烧，立即触发「骤雾」并抽 2 牌。",
                UpgradedEffects = new List<EffectSpec>
                {
                    EffectSpec.Damage(9, ElementType.Ice),
                    EffectSpec.IceFireClashDraw(2)
                }
            });

            // ===== POISON (4) =====
            AddCard(new CardDefinition
            {
                Id = "card_poison_sting",
                DisplayName = "毒刺",
                Element = ElementType.Poison,
                Category = CardCategory.Attack,
                TargetRule = TargetRule.SingleEnemy,
                ApCost = 1,
                CoinPrice = 45,
                Description = "造成 6 伤害，施加 2 层蚀毒。",
                Effects = new List<EffectSpec>
                {
                    EffectSpec.Damage(6, ElementType.Poison),
                    EffectSpec.ApplyMark(MarkType.Poison, 2)
                },
                UpgradedDescription = "造成 8 伤害，施加 3 层蚀毒。",
                UpgradedEffects = new List<EffectSpec>
                {
                    EffectSpec.Damage(8, ElementType.Poison),
                    EffectSpec.ApplyMark(MarkType.Poison, 3)
                }
            });

            AddCard(new CardDefinition
            {
                Id = "card_poison_bog",
                DisplayName = "沼泽浸染",
                Element = ElementType.Poison,
                Category = CardCategory.Corridor,
                TargetRule = TargetRule.CorridorZone,
                ApCost = 1,
                CoinPrice = 65,
                Description = "浸染目标廊段为毒沼(3回合)，段内全敌 +1 蚀毒。",
                Effects = new List<EffectSpec>
                {
                    EffectSpec.InfuseZone(ZoneTerrain.Toxic, 3),
                    EffectSpec.ApplyMark(MarkType.Poison, 1, true)
                },
                UpgradedDescription = "浸染目标廊段为毒沼(3回合)，段内全敌 +2 蚀毒。",
                UpgradedEffects = new List<EffectSpec>
                {
                    EffectSpec.InfuseZone(ZoneTerrain.Toxic, 3),
                    EffectSpec.ApplyMark(MarkType.Poison, 2, true)
                }
            });

            AddCard(new CardDefinition
            {
                Id = "card_poison_mist",
                DisplayName = "腐蚀之雾",
                Element = ElementType.Poison,
                Category = CardCategory.Skill,
                TargetRule = TargetRule.AllEnemies,
                ApCost = 2,
                CoinPrice = 75,
                Description = "全体敌人 +2 蚀毒并削减 5 点护甲。",
                Effects = new List<EffectSpec>
                {
                    EffectSpec.ApplyMark(MarkType.Poison, 2, false, true),
                    EffectSpec.ShredArmor(5, true)
                },
                UpgradedDescription = "全体敌人 +3 蚀毒并削减 8 点护甲。",
                UpgradedEffects = new List<EffectSpec>
                {
                    EffectSpec.ApplyMark(MarkType.Poison, 3, false, true),
                    EffectSpec.ShredArmor(8, true)
                }
            });

            AddCard(new CardDefinition
            {
                Id = "card_poison_boil",
                DisplayName = "毒血沸腾",
                Element = ElementType.Poison,
                Category = CardCategory.Attack,
                TargetRule = TargetRule.SingleEnemy,
                ApCost = 1,
                CoinPrice = 80,
                Description = "立即额外结算一次目标蚀毒伤害（不消耗层数）。",
                Effects = new List<EffectSpec> { EffectSpec.TriggerPoisonNow(0) },
                UpgradedDescription = "先挂 2 层蚀毒，再立即额外结算一次蚀毒伤害。",
                UpgradedEffects = new List<EffectSpec> { EffectSpec.TriggerPoisonNow(2) }
            });

            // ===== THUNDER (4) =====
            AddCard(new CardDefinition
            {
                Id = "card_thunder_arc",
                DisplayName = "落雷引弧",
                Element = ElementType.Thunder,
                Category = CardCategory.Attack,
                TargetRule = TargetRule.SingleEnemy,
                ApCost = 1,
                CoinPrice = 55,
                Description = "造成 7 伤害，引爆目标印记（湿润/雷域自动传导）。",
                Effects = new List<EffectSpec>
                {
                    EffectSpec.Damage(7, ElementType.Thunder),
                    EffectSpec.Detonate(ElementType.Thunder, false)
                },
                UpgradedDescription = "造成 10 伤害，引爆目标印记。",
                UpgradedEffects = new List<EffectSpec>
                {
                    EffectSpec.Damage(10, ElementType.Thunder),
                    EffectSpec.Detonate(ElementType.Thunder, false)
                }
            });

            AddCard(new CardDefinition
            {
                Id = "card_thunder_field",
                DisplayName = "雷域降临",
                Element = ElementType.Thunder,
                Category = CardCategory.Corridor,
                TargetRule = TargetRule.CorridorZone,
                ApCost = 2,
                CoinPrice = 75,
                Description = "浸染目标廊段为雷域(3回合)，对段内全敌造成 8 伤害。",
                Effects = new List<EffectSpec>
                {
                    EffectSpec.InfuseZone(ZoneTerrain.Charged, 3),
                    EffectSpec.Damage(8, ElementType.Thunder, true)
                },
                UpgradedDescription = "浸染目标廊段为雷域(3回合)，对段内全敌造成 12 伤害。",
                UpgradedEffects = new List<EffectSpec>
                {
                    EffectSpec.InfuseZone(ZoneTerrain.Charged, 3),
                    EffectSpec.Damage(12, ElementType.Thunder, true)
                }
            });

            AddCard(new CardDefinition
            {
                Id = "card_thunder_surge",
                DisplayName = "连锁高压",
                Element = ElementType.Thunder,
                Category = CardCategory.Attack,
                TargetRule = TargetRule.SingleEnemy,
                ApCost = 2,
                CoinPrice = 85,
                Description = "造成 10 伤害并引爆；传导伤害提升至 100%。",
                Effects = new List<EffectSpec>
                {
                    EffectSpec.Damage(10, ElementType.Thunder),
                    EffectSpec.Detonate(ElementType.Thunder, true)
                },
                UpgradedDescription = "造成 14 伤害并引爆；传导伤害提升至 100%。",
                UpgradedEffects = new List<EffectSpec>
                {
                    EffectSpec.Damage(14, ElementType.Thunder),
                    EffectSpec.Detonate(ElementType.Thunder, true)
                }
            });

            AddCard(new CardDefinition
            {
                Id = "card_thunder_pulse",
                DisplayName = "过载脉冲",
                Element = ElementType.Thunder,
                Category = CardCategory.Skill,
                TargetRule = TargetRule.SelfOrNone,
                ApCost = 0,
                CoinPrice = 70,
                Exhaust = true,
                Description = "+1 AP，抽 1 牌，向弃牌堆洗入 1 张静电干扰，消耗。",
                Effects = new List<EffectSpec>
                {
                    EffectSpec.GainAp(1),
                    EffectSpec.Draw(1),
                    EffectSpec.AddCardToDiscard("curse_static_jam", 1)
                },
                UpgradedDescription = "+2 AP，抽 1 牌，向弃牌堆洗入 1 张静电干扰，消耗。",
                UpgradedEffects = new List<EffectSpec>
                {
                    EffectSpec.GainAp(2),
                    EffectSpec.Draw(1),
                    EffectSpec.AddCardToDiscard("curse_static_jam", 1)
                }
            });

            // ===== WIND (4) =====
            AddCard(new CardDefinition
            {
                Id = "card_wind_push",
                DisplayName = "疾风推斥",
                Element = ElementType.Wind,
                Category = CardCategory.Attack,
                TargetRule = TargetRule.SingleEnemy,
                ApCost = 1,
                CoinPrice = 55,
                Description = "造成 7 伤害，击退 1 格并引爆印记。",
                Effects = new List<EffectSpec>
                {
                    EffectSpec.Damage(7, ElementType.Wind),
                    EffectSpec.PushPull(1),
                    EffectSpec.Detonate(ElementType.Wind, false)
                },
                UpgradedDescription = "造成 10 伤害，击退 2 格并引爆印记。",
                UpgradedEffects = new List<EffectSpec>
                {
                    EffectSpec.Damage(10, ElementType.Wind),
                    EffectSpec.PushPull(2),
                    EffectSpec.Detonate(ElementType.Wind, false)
                }
            });

            AddCard(new CardDefinition
            {
                Id = "card_wind_pull",
                DisplayName = "涡流牵引",
                Element = ElementType.Wind,
                Category = CardCategory.Skill,
                TargetRule = TargetRule.SingleEnemy,
                ApCost = 1,
                UpgradedApCost = 0,
                CoinPrice = 65,
                Description = "将目标拉近至前廊，挂失衡并抽 1 牌。",
                Effects = new List<EffectSpec>
                {
                    EffectSpec.PushPull(-2),
                    EffectSpec.ApplyMark(MarkType.OffBalance, 2),
                    EffectSpec.Draw(1)
                },
                UpgradedDescription = "0 AP：将目标拉近至前廊，挂失衡并抽 1 牌。",
                UpgradedEffects = new List<EffectSpec>
                {
                    EffectSpec.PushPull(-2),
                    EffectSpec.ApplyMark(MarkType.OffBalance, 2),
                    EffectSpec.Draw(1)
                }
            });

            AddCard(new CardDefinition
            {
                Id = "card_wind_ward",
                DisplayName = "风幕护体",
                Element = ElementType.Wind,
                Category = CardCategory.Skill,
                TargetRule = TargetRule.SelfOrNone,
                ApCost = 1,
                CoinPrice = 50,
                Description = "获得 8 点风幕（回合末剩余护幕下回合 +1 抽），保留 1 张手牌。",
                Effects = new List<EffectSpec>
                {
                    EffectSpec.Ward(8, ElementType.Wind),
                    EffectSpec.RetainHandCard(1)
                },
                UpgradedDescription = "获得 11 点风幕，保留 1 张手牌。",
                UpgradedEffects = new List<EffectSpec>
                {
                    EffectSpec.Ward(11, ElementType.Wind),
                    EffectSpec.RetainHandCard(1)
                }
            });

            AddCard(new CardDefinition
            {
                Id = "card_wind_fan",
                DisplayName = "煽风点火",
                Element = ElementType.Wind,
                Category = CardCategory.Corridor,
                TargetRule = TargetRule.AllEnemies,
                ApCost = 1,
                CoinPrice = 70,
                Description = "将所有廊段地脉向右蔓延 1 格，并对全体敌人造成 5 伤害。",
                Effects = new List<EffectSpec>
                {
                    EffectSpec.ShiftTerrainsRight(),
                    EffectSpec.Damage(5, ElementType.Wind, false, true)
                },
                UpgradedDescription = "将所有廊段地脉向右蔓延 1 格，全体 9 伤害并抽 1 牌。",
                UpgradedEffects = new List<EffectSpec>
                {
                    EffectSpec.ShiftTerrainsRight(),
                    EffectSpec.Damage(9, ElementType.Wind, false, true),
                    EffectSpec.Draw(1)
                }
            });

            // ===== LIGHT (4) =====
            AddCard(new CardDefinition
            {
                Id = "card_light_bolt",
                DisplayName = "圣光矢",
                Element = ElementType.Light,
                Category = CardCategory.Attack,
                TargetRule = TargetRule.SingleEnemy,
                ApCost = 1,
                CoinPrice = 50,
                Description = "造成 8 伤害，施加 2 回合圣痕（命中回血/护幕）。",
                Effects = new List<EffectSpec>
                {
                    EffectSpec.Damage(8, ElementType.Light),
                    EffectSpec.ApplyMark(MarkType.Sanctify, 2)
                },
                UpgradedDescription = "造成 11 伤害，施加 3 回合圣痕。",
                UpgradedEffects = new List<EffectSpec>
                {
                    EffectSpec.Damage(11, ElementType.Light),
                    EffectSpec.ApplyMark(MarkType.Sanctify, 3)
                }
            });

            AddCard(new CardDefinition
            {
                Id = "card_light_ward",
                DisplayName = "圣幕护体",
                Element = ElementType.Light,
                Category = CardCategory.Skill,
                TargetRule = TargetRule.SelfOrNone,
                ApCost = 1,
                CoinPrice = 50,
                Description = "获得 10 点圣幕（护幕被击破时回复 6 生命）。",
                Effects = new List<EffectSpec> { EffectSpec.Ward(10, ElementType.Light) },
                UpgradedDescription = "获得 14 点圣幕。",
                UpgradedEffects = new List<EffectSpec> { EffectSpec.Ward(14, ElementType.Light) }
            });

            AddCard(new CardDefinition
            {
                Id = "card_light_prism",
                DisplayName = "棱光折射",
                Element = ElementType.Light,
                Category = CardCategory.Skill,
                TargetRule = TargetRule.SelfOrNone,
                ApCost = 1,
                CoinPrice = 75,
                Description = "复制回响槽最右侧元素 1 次并抽 1 牌。",
                Effects = new List<EffectSpec>
                {
                    EffectSpec.DuplicateLastEcho(),
                    EffectSpec.Draw(1)
                },
                UpgradedDescription = "复制回响槽最右侧元素 1 次并抽 2 牌。",
                UpgradedEffects = new List<EffectSpec>
                {
                    EffectSpec.DuplicateLastEcho(),
                    EffectSpec.Draw(2)
                }
            });

            AddCard(new CardDefinition
            {
                Id = "card_light_purify",
                DisplayName = "圣域净化",
                Element = ElementType.Light,
                Category = CardCategory.Skill,
                TargetRule = TargetRule.SelfOrNone,
                ApCost = 2,
                CoinPrice = 85,
                Exhaust = true,
                Description = "回复 16 生命，清除减抽惩罚，获得 10 圣幕，消耗。",
                Effects = new List<EffectSpec>
                {
                    EffectSpec.Heal(16),
                    EffectSpec.Cleanse(),
                    EffectSpec.Ward(10, ElementType.Light)
                },
                UpgradedDescription = "回复 22 生命，清除减抽惩罚，获得 12 圣幕，消耗。",
                UpgradedEffects = new List<EffectSpec>
                {
                    EffectSpec.Heal(22),
                    EffectSpec.Cleanse(),
                    EffectSpec.Ward(12, ElementType.Light)
                }
            });

            // ===== CURSES (2) =====
            AddCard(new CardDefinition
            {
                Id = "curse_static_jam",
                DisplayName = "静电干扰",
                Element = ElementType.None,
                Category = CardCategory.Curse,
                TargetRule = TargetRule.SelfOrNone,
                ApCost = 1,
                Exhaust = true,
                Description = "干扰牌：花 1 AP 消耗以清理。",
                Effects = new List<EffectSpec>()
            });

            AddCard(new CardDefinition
            {
                Id = "curse_leyline_clog",
                DisplayName = "地脉淤塞",
                Element = ElementType.None,
                Category = CardCategory.Curse,
                TargetRule = TargetRule.SelfOrNone,
                ApCost = 0,
                Unplayable = true,
                CurseDrawPenaltyIfHeld = true,
                Description = "不可打出；回合末留在手牌则下回合抽牌 -1。",
                Effects = new List<EffectSpec>()
            });
        }

        private void RegisterStaffs()
        {
            _staffs["staff_cinder_scepter"] = new StaffDefinition
            {
                Id = "staff_cinder_scepter",
                DisplayName = "炽燃权杖",
                Subtitle = "纯火浸染 · 焦土爆燃",
                PassiveDescription = "每场战斗开始时，自动将前廊浸染为焦土(2回合)。",
                UnlockedByDefault = true,
                AshUnlockCost = 0,
                StartingMaxHp = 82,
                StarterDeckCardIds = new List<string>
                {
                    "card_fire_spark", "card_fire_spark", "card_fire_spark", "card_fire_spark",
                    "card_fire_ward", "card_fire_ward", "card_fire_ward",
                    "card_wind_fan", "card_wind_push", "card_fire_rift"
                }
            };

            _staffs["staff_frost_prism"] = new StaffDefinition
            {
                Id = "staff_frost_prism",
                DisplayName = "霜雷棱镜",
                Subtitle = "冰水铺场 · 雷电传导",
                PassiveDescription = "触发「骤雾」或雷系传导时，获得 4 点护幕。",
                UnlockedByDefault = true,
                AshUnlockCost = 0,
                StartingMaxHp = 80,
                StarterDeckCardIds = new List<string>
                {
                    "card_ice_arrow", "card_ice_arrow", "card_ice_arrow", "card_ice_arrow",
                    "card_ice_ward", "card_ice_ward", "card_ice_ward",
                    "card_thunder_arc", "card_thunder_arc", "card_ice_clash"
                }
            };

            _staffs["staff_miasma_lantern"] = new StaffDefinition
            {
                Id = "staff_miasma_lantern",
                DisplayName = "瘴风提灯",
                Subtitle = "位移推拉 · 毒沼扩散",
                PassiveDescription = "每回合首次位移敌人时，对其施加 1 层蚀毒。",
                UnlockedByDefault = false,
                AshUnlockCost = 40,
                StartingMaxHp = 78,
                StarterDeckCardIds = new List<string>
                {
                    "card_poison_sting", "card_poison_sting", "card_poison_sting", "card_poison_sting",
                    "card_wind_ward", "card_wind_ward", "card_wind_ward",
                    "card_wind_push", "card_wind_push", "card_poison_bog"
                }
            };

            _staffs["staff_radiant_astrolabe"] = new StaffDefinition
            {
                Id = "staff_radiant_astrolabe",
                DisplayName = "圣辉星盘",
                Subtitle = "异色回响 · 圣痕续航",
                PassiveDescription = "触发「流转回响」时，额外回复 5 点生命。",
                UnlockedByDefault = false,
                AshUnlockCost = 60,
                StartingMaxHp = 80,
                StarterDeckCardIds = new List<string>
                {
                    "card_light_bolt", "card_light_bolt", "card_light_bolt",
                    "card_light_ward", "card_light_ward", "card_light_ward",
                    "card_light_prism", "card_light_prism",
                    "card_fire_spark", "card_thunder_arc"
                }
            };
        }

        private void RegisterCores()
        {
            _cores["core_tuning_fork"] = new CorridorCoreDefinition
            {
                Id = "core_tuning_fork",
                DisplayName = "导魔音叉",
                Description = "触发「传导」时，额外推入 1 颗雷元素，并使传导伤害 +3。",
                CoinPrice = 120
            };
            _cores["core_reversal_hourglass"] = new CorridorCoreDefinition
            {
                Id = "core_reversal_hourglass",
                DisplayName = "逆流沙漏",
                Description = "每场战斗前 3 回合，推拉方向反转且碰撞伤害翻倍。",
                CoinPrice = 110
            };
            _cores["core_ash_furnace"] = new CorridorCoreDefinition
            {
                Id = "core_ash_furnace",
                DisplayName = "灰烬熔炉",
                Description = "每消耗一张牌，永久最大生命 +4，并回复 4 点生命。",
                CoinPrice = 130
            };
            _cores["core_twin_crystal"] = new CorridorCoreDefinition
            {
                Id = "core_twin_crystal",
                DisplayName = "双生晶核",
                Description = "每回合打出的第 1 张「地脉」牌费用 -1，并获得 3 点护幕。",
                CoinPrice = 125
            };
            _cores["core_frost_fire"] = new CorridorCoreDefinition
            {
                Id = "core_frost_fire",
                DisplayName = "霜火同源",
                Description = "触发「骤雾」时不清除灼烧，且额外造成 16 伤害。",
                CoinPrice = 135
            };
            _cores["core_resonant_prism"] = new CorridorCoreDefinition
            {
                Id = "core_resonant_prism",
                DisplayName = "共鸣棱镜",
                Description = "所有元素反应伤害 +4（引爆、传导、骤雾、瘴爆均生效）。",
                CoinPrice = 150
            };
            _cores["core_starflow_gear"] = new CorridorCoreDefinition
            {
                Id = "core_starflow_gear",
                DisplayName = "星轨枢纽",
                Description = "AP 上限 +1；每回合开始时获得 3 点护幕。",
                CoinPrice = 160
            };
            _cores["core_ember_lens"] = new CorridorCoreDefinition
            {
                Id = "core_ember_lens",
                DisplayName = "焰心透镜",
                Description = "所有火焰元素伤害 +25%。",
                CoinPrice = 145
            };
            _cores["core_glacier_sigil"] = new CorridorCoreDefinition
            {
                Id = "core_glacier_sigil",
                DisplayName = "霜痕徽记",
                Description = "所有冰系元素伤害 +25%。",
                CoinPrice = 145
            };
            _cores["core_storm_anchor"] = new CorridorCoreDefinition
            {
                Id = "core_storm_anchor",
                DisplayName = "雷暴锚",
                Description = "所有雷系元素伤害 +25%。",
                CoinPrice = 150
            };
            _cores["core_verdant_vial"] = new CorridorCoreDefinition
            {
                Id = "core_verdant_vial",
                DisplayName = "翠芽药剂",
                Description = "每场战斗开始时回复 18 点生命。",
                CoinPrice = 140
            };
            _cores["core_gilded_die"] = new CorridorCoreDefinition
            {
                Id = "core_gilded_die",
                DisplayName = "鎏金骰",
                Description = "战斗获得的晶币 +25%，元素伤害 +5%。",
                CoinPrice = 155
            };
            _cores["core_mirror_shard"] = new CorridorCoreDefinition
            {
                Id = "core_mirror_shard",
                DisplayName = "镜面碎片",
                Description = "每场战斗首次受到伤害时，反弹 14 点伤害。",
                CoinPrice = 150
            };
            _cores["core_timekeeper"] = new CorridorCoreDefinition
            {
                Id = "core_timekeeper",
                DisplayName = "刻漏齿轮",
                Description = "每回合开始时，若手牌少于 4 张则额外抽 1 张。",
                CoinPrice = 165
            };
        }

        private void AddEnemy(EnemyDefinition e)
        {
            _enemies[e.Id] = e;
        }

        private void RegisterEnemies()
        {
            // ===== ACT 1: 火之回廊 =====
            AddEnemy(new EnemyDefinition
            {
                Id = "enemy_fire_imp",
                DisplayName = "焰苗小鬼",
                Role = EnemyRole.Minion,
                Archetype = EnemyArchetype.Skirmisher,
                PreferredZone = 1,
                MaxHp = 34,
                BaseAttack = 8,
                StartArmor = 0,
                Passive = EnemyPassiveKind.Ember,
                PassiveValue = 2,
                SpecialInterval = 99
            });
            AddEnemy(new EnemyDefinition
            {
                Id = "enemy_lava_guard",
                DisplayName = "熔岩守卫",
                Role = EnemyRole.Elite,
                Archetype = EnemyArchetype.MeleeBruiser,
                PreferredZone = 0,
                MaxHp = 68,
                BaseAttack = 14,
                StartArmor = 6,
                Passive = EnemyPassiveKind.Ember,
                PassiveValue = 2,
                SpecialInterval = 3,
                SpecialKind = IntentKind.Fortify,
                SpecialValue = 6
            });
            AddEnemy(new EnemyDefinition
            {
                Id = "enemy_cinder_archer",
                DisplayName = "余烬火弓",
                Role = EnemyRole.Minion,
                Archetype = EnemyArchetype.RangedCaster,
                PreferredZone = 2,
                MaxHp = 30,
                BaseAttack = 10,
                StartArmor = 0,
                Passive = EnemyPassiveKind.None,
                SpecialInterval = 3,
                SpecialKind = IntentKind.HeavyCharge,
                SpecialValue = 150
            });
            AddEnemy(new EnemyDefinition
            {
                Id = "boss_cinder_lord",
                DisplayName = "炽焰领主",
                Role = EnemyRole.Boss,
                Archetype = EnemyArchetype.Boss,
                PreferredZone = 0,
                MaxHp = 130,
                BaseAttack = 13,
                StartArmor = 4,
                Passive = EnemyPassiveKind.Ember,
                PassiveValue = 1,
                Phase2HpPct = 50,
                Phase2AtkBonus = 3,
                Phase2ArmorBonus = 4,
                Phase2ZoneTerrain = ZoneTerrain.Scorched,
                SpecialInterval = 3,
                SpecialKind = IntentKind.InfuseZone,
                SpecialTerrain = ZoneTerrain.Scorched
            });

            // ===== ACT 2: 水雷回廊 =====
            AddEnemy(new EnemyDefinition
            {
                Id = "enemy_tide_acolyte",
                DisplayName = "潮汐侍从",
                Role = EnemyRole.Minion,
                Archetype = EnemyArchetype.MeleeBruiser,
                PreferredZone = 0,
                MaxHp = 40,
                BaseAttack = 9,
                StartArmor = 2,
                Passive = EnemyPassiveKind.Tide,
                PassiveValue = 8,
                SpecialInterval = 99
            });
            AddEnemy(new EnemyDefinition
            {
                Id = "enemy_abyss_priest",
                DisplayName = "深海祭司",
                Role = EnemyRole.Elite,
                Archetype = EnemyArchetype.RangedCaster,
                PreferredZone = 2,
                MaxHp = 58,
                BaseAttack = 10,
                StartArmor = 2,
                Passive = EnemyPassiveKind.Tide,
                PassiveValue = 8,
                SpecialInterval = 2,
                SpecialKind = IntentKind.HealAllies,
                SpecialValue = 12
            });
            AddEnemy(new EnemyDefinition
            {
                Id = "enemy_arc_wisp",
                DisplayName = "电弧游魂",
                Role = EnemyRole.Minion,
                Archetype = EnemyArchetype.Skirmisher,
                PreferredZone = 1,
                MaxHp = 36,
                BaseAttack = 10,
                StartArmor = 0,
                Passive = EnemyPassiveKind.Static,
                PassiveValue = 2,
                SpecialInterval = 99
            });
            AddEnemy(new EnemyDefinition
            {
                Id = "enemy_storm_beast",
                DisplayName = "雷暴巨兽",
                Role = EnemyRole.Elite,
                Archetype = EnemyArchetype.MeleeBruiser,
                PreferredZone = 0,
                MaxHp = 74,
                BaseAttack = 13,
                StartArmor = 4,
                Passive = EnemyPassiveKind.Static,
                PassiveValue = 3,
                SpecialInterval = 3,
                SpecialKind = IntentKind.MultiStrike,
                SpecialValue = 3
            });
            AddEnemy(new EnemyDefinition
            {
                Id = "boss_thunder_warden",
                DisplayName = "霆狱领主",
                Role = EnemyRole.Boss,
                Archetype = EnemyArchetype.Boss,
                PreferredZone = 1,
                MaxHp = 140,
                BaseAttack = 13,
                StartArmor = 6,
                Passive = EnemyPassiveKind.Static,
                PassiveValue = 2,
                Phase2HpPct = 50,
                Phase2AtkBonus = 2,
                Phase2ArmorBonus = 4,
                Phase2ZoneTerrain = ZoneTerrain.Charged,
                SpecialInterval = 3,
                SpecialKind = IntentKind.MultiStrike,
                SpecialValue = 3
            });

            // ===== ACT 3: 暗影终廊 =====
            AddEnemy(new EnemyDefinition
            {
                Id = "enemy_gale_harpy",
                DisplayName = "裂空羽妖",
                Role = EnemyRole.Minion,
                Archetype = EnemyArchetype.Skirmisher,
                PreferredZone = 1,
                MaxHp = 40,
                BaseAttack = 11,
                StartArmor = 0,
                Passive = EnemyPassiveKind.Gale,
                PassiveValue = 20,
                SpecialInterval = 99
            });
            AddEnemy(new EnemyDefinition
            {
                Id = "enemy_rock_colossus",
                DisplayName = "山岳巨像",
                Role = EnemyRole.Elite,
                Archetype = EnemyArchetype.MeleeBruiser,
                PreferredZone = 0,
                MaxHp = 84,
                BaseAttack = 15,
                StartArmor = 10,
                Passive = EnemyPassiveKind.Bulwark,
                PassiveValue = 4,
                SpecialInterval = 3,
                SpecialKind = IntentKind.HeavyCharge,
                SpecialValue = 160
            });
            AddEnemy(new EnemyDefinition
            {
                Id = "enemy_shadow_cultist",
                DisplayName = "噬影教徒",
                Role = EnemyRole.Minion,
                Archetype = EnemyArchetype.RangedCaster,
                PreferredZone = 2,
                MaxHp = 44,
                BaseAttack = 12,
                StartArmor = 2,
                Passive = EnemyPassiveKind.Dread,
                PassiveValue = 25,
                SpecialInterval = 3,
                SpecialKind = IntentKind.BuffAttack,
                SpecialValue = 3
            });
            AddEnemy(new EnemyDefinition
            {
                Id = "boss_final_sovereign",
                DisplayName = "终焉之主",
                Role = EnemyRole.Boss,
                Archetype = EnemyArchetype.Boss,
                PreferredZone = 1,
                MaxHp = 155,
                BaseAttack = 14,
                StartArmor = 6,
                Passive = EnemyPassiveKind.Dread,
                PassiveValue = 25,
                Phase2HpPct = 50,
                Phase2AtkBonus = 3,
                Phase2ArmorBonus = 4,
                Phase2ZoneTerrain = ZoneTerrain.Toxic,
                SpecialInterval = 3,
                SpecialKind = IntentKind.MultiStrike,
                SpecialValue = 3
            });

            // ===== ACT 2: 水之回廊 (Tide / Healing) =====
            // 渊潮领主: 低血潮汐回复 + 祭司治疗友军，半血「怒潮」阶段浸染湿润。
            AddEnemy(new EnemyDefinition
            {
                Id = "boss_tide_sovereign",
                DisplayName = "渊潮领主",
                Role = EnemyRole.Boss,
                Archetype = EnemyArchetype.Boss,
                PreferredZone = 1,
                MaxHp = 142,
                BaseAttack = 12,
                StartArmor = 5,
                Passive = EnemyPassiveKind.Tide,
                PassiveValue = 8,
                Phase2HpPct = 50,
                Phase2AtkBonus = 2,
                Phase2ArmorBonus = 4,
                Phase2ZoneTerrain = ZoneTerrain.Wet,
                SpecialInterval = 2,
                SpecialKind = IntentKind.HealAllies,
                SpecialValue = 10
            });
            AddEnemy(new EnemyDefinition
            {
                Id = "enemy_water_chanter",
                DisplayName = "潮诵祭司",
                Role = EnemyRole.Elite,
                Archetype = EnemyArchetype.RangedCaster,
                PreferredZone = 2,
                MaxHp = 60,
                BaseAttack = 10,
                StartArmor = 2,
                Passive = EnemyPassiveKind.Tide,
                PassiveValue = 8,
                SpecialInterval = 2,
                SpecialKind = IntentKind.HealAllies,
                SpecialValue = 10
            });

            // ===== ACT 4: 风之回廊 (Gale / MultiStrike) =====
            // 天穹领主: 概率闪避 + 多段连击考验护盾，半血「裂空」阶段。
            AddEnemy(new EnemyDefinition
            {
                Id = "boss_sky_warden",
                DisplayName = "天穹领主",
                Role = EnemyRole.Boss,
                Archetype = EnemyArchetype.Boss,
                PreferredZone = 1,
                MaxHp = 148,
                BaseAttack = 14,
                StartArmor = 4,
                Passive = EnemyPassiveKind.Gale,
                PassiveValue = 20,
                Phase2HpPct = 50,
                Phase2AtkBonus = 3,
                Phase2ArmorBonus = 3,
                Phase2ZoneTerrain = ZoneTerrain.Frost,
                SpecialInterval = 3,
                SpecialKind = IntentKind.MultiStrike,
                SpecialValue = 4
            });
            AddEnemy(new EnemyDefinition
            {
                Id = "enemy_wind_ranger",
                DisplayName = "裂空羽卫",
                Role = EnemyRole.Elite,
                Archetype = EnemyArchetype.Skirmisher,
                PreferredZone = 1,
                MaxHp = 62,
                BaseAttack = 12,
                StartArmor = 2,
                Passive = EnemyPassiveKind.Gale,
                PassiveValue = 25,
                SpecialInterval = 3,
                SpecialKind = IntentKind.MultiStrike,
                SpecialValue = 3
            });
            AddEnemy(new EnemyDefinition
            {
                Id = "enemy_wind_sprite",
                DisplayName = "风旋精灵",
                Role = EnemyRole.Minion,
                Archetype = EnemyArchetype.Skirmisher,
                PreferredZone = 1,
                MaxHp = 34,
                BaseAttack = 10,
                StartArmor = 0,
                Passive = EnemyPassiveKind.Gale,
                PassiveValue = 20,
                SpecialInterval = 99
            });

            // ===== ACT 5: 岩之回廊 (Bulwark / HeavyCharge) =====
            // 地脉领主: 行动后叠甲 + 蓄力重击，半血「地动」阶段。
            AddEnemy(new EnemyDefinition
            {
                Id = "boss_terrain_lord",
                DisplayName = "地脉领主",
                Role = EnemyRole.Boss,
                Archetype = EnemyArchetype.Boss,
                PreferredZone = 0,
                MaxHp = 168,
                BaseAttack = 13,
                StartArmor = 12,
                Passive = EnemyPassiveKind.Bulwark,
                PassiveValue = 6,
                Phase2HpPct = 50,
                Phase2AtkBonus = 3,
                Phase2ArmorBonus = 6,
                Phase2ZoneTerrain = ZoneTerrain.Frost,
                SpecialInterval = 3,
                SpecialKind = IntentKind.HeavyCharge,
                SpecialValue = 185
            });
            AddEnemy(new EnemyDefinition
            {
                Id = "enemy_stone_sentinel",
                DisplayName = "岩脉哨卫",
                Role = EnemyRole.Elite,
                Archetype = EnemyArchetype.MeleeBruiser,
                PreferredZone = 0,
                MaxHp = 88,
                BaseAttack = 13,
                StartArmor = 12,
                Passive = EnemyPassiveKind.Bulwark,
                PassiveValue = 5,
                SpecialInterval = 3,
                SpecialKind = IntentKind.HeavyCharge,
                SpecialValue = 170
            });
            AddEnemy(new EnemyDefinition
            {
                Id = "enemy_stone_grunt",
                DisplayName = "砾岩卫士",
                Role = EnemyRole.Minion,
                Archetype = EnemyArchetype.MeleeBruiser,
                PreferredZone = 0,
                MaxHp = 50,
                BaseAttack = 10,
                StartArmor = 8,
                Passive = EnemyPassiveKind.Bulwark,
                PassiveValue = 4,
                SpecialInterval = 99
            });

            // ===== ACT 6: 暗之回廊 (Dread / Execution) =====
            AddEnemy(new EnemyDefinition
            {
                Id = "enemy_dusk_knight",
                DisplayName = "暮影骑士",
                Role = EnemyRole.Elite,
                Archetype = EnemyArchetype.MeleeBruiser,
                PreferredZone = 0,
                MaxHp = 78,
                BaseAttack = 15,
                StartArmor = 5,
                Passive = EnemyPassiveKind.Dread,
                PassiveValue = 25,
                SpecialInterval = 3,
                SpecialKind = IntentKind.HeavyCharge,
                SpecialValue = 175
            });
        }

        private void RegisterEncounters()
        {
            // ===== 六面世界：每幕 1 普通 + 1 精英 + 1 守关领主 =====
            // GenerateDoorsForCurrentStep 依赖每幕恰好 3 个遭遇：[0]普通 [1]精英 [2]Boss

            // Act 0 · 火之回廊 —— 炽焰领主
            _encounters.Add(new EncounterDefinition
            {
                Id = "enc_act1_n1", DisplayName = "余烬入口", ActIndex = 0,
                InitialZones = new[] { ZoneTerrain.Neutral, ZoneTerrain.Neutral, ZoneTerrain.Neutral },
                Spawns = new List<EnemySpawnSpec>
                {
                    new EnemySpawnSpec { EnemyId = "enemy_fire_imp", ZoneOverride = 0 },
                    new EnemySpawnSpec { EnemyId = "enemy_cinder_archer", ZoneOverride = 2 }
                }
            });
            _encounters.Add(new EncounterDefinition
            {
                Id = "enc_act1_e1", DisplayName = "焦土守卫", ActIndex = 0, IsElite = true,
                InitialZones = new[] { ZoneTerrain.Scorched, ZoneTerrain.Neutral, ZoneTerrain.Neutral },
                Spawns = new List<EnemySpawnSpec>
                {
                    new EnemySpawnSpec { EnemyId = "enemy_lava_guard", ZoneOverride = 0 },
                    new EnemySpawnSpec { EnemyId = "enemy_cinder_archer", ZoneOverride = 2 }
                }
            });
            _encounters.Add(new EncounterDefinition
            {
                Id = "enc_act1_boss", DisplayName = "炽焰王座", ActIndex = 0, IsBoss = true,
                InitialZones = new[] { ZoneTerrain.Scorched, ZoneTerrain.Neutral, ZoneTerrain.Neutral },
                Spawns = new List<EnemySpawnSpec> { new EnemySpawnSpec { EnemyId = "boss_cinder_lord", ZoneOverride = 0 } }
            });

            // Act 1 · 水之回廊 —— 渊潮领主
            _encounters.Add(new EncounterDefinition
            {
                Id = "enc_act2_n1", DisplayName = "潮汐浅滩", ActIndex = 1,
                InitialZones = new[] { ZoneTerrain.Wet, ZoneTerrain.Neutral, ZoneTerrain.Neutral },
                Spawns = new List<EnemySpawnSpec>
                {
                    new EnemySpawnSpec { EnemyId = "enemy_tide_acolyte", ZoneOverride = 0 },
                    new EnemySpawnSpec { EnemyId = "enemy_abyss_priest", ZoneOverride = 2 }
                }
            });
            _encounters.Add(new EncounterDefinition
            {
                Id = "enc_act2_e1", DisplayName = "潮诵祭坛", ActIndex = 1, IsElite = true,
                InitialZones = new[] { ZoneTerrain.Wet, ZoneTerrain.Wet, ZoneTerrain.Neutral },
                Spawns = new List<EnemySpawnSpec>
                {
                    new EnemySpawnSpec { EnemyId = "enemy_water_chanter", ZoneOverride = 1 },
                    new EnemySpawnSpec { EnemyId = "enemy_tide_acolyte", ZoneOverride = 0 }
                }
            });
            _encounters.Add(new EncounterDefinition
            {
                Id = "enc_act2_boss", DisplayName = "渊潮圣殿", ActIndex = 1, IsBoss = true,
                InitialZones = new[] { ZoneTerrain.Wet, ZoneTerrain.Neutral, ZoneTerrain.Wet },
                Spawns = new List<EnemySpawnSpec> { new EnemySpawnSpec { EnemyId = "boss_tide_sovereign", ZoneOverride = 1 } }
            });

            // Act 2 · 雷之回廊 —— 霆狱领主
            _encounters.Add(new EncounterDefinition
            {
                Id = "enc_act3_n1", DisplayName = "紫电回廊", ActIndex = 2,
                InitialZones = new[] { ZoneTerrain.Neutral, ZoneTerrain.Charged, ZoneTerrain.Neutral },
                Spawns = new List<EnemySpawnSpec>
                {
                    new EnemySpawnSpec { EnemyId = "enemy_arc_wisp", ZoneOverride = 1 },
                    new EnemySpawnSpec { EnemyId = "enemy_cinder_archer", ZoneOverride = 2 }
                }
            });
            _encounters.Add(new EncounterDefinition
            {
                Id = "enc_act3_e1", DisplayName = "雷暴祭坛", ActIndex = 2, IsElite = true,
                InitialZones = new[] { ZoneTerrain.Wet, ZoneTerrain.Charged, ZoneTerrain.Neutral },
                Spawns = new List<EnemySpawnSpec>
                {
                    new EnemySpawnSpec { EnemyId = "enemy_storm_beast", ZoneOverride = 0 },
                    new EnemySpawnSpec { EnemyId = "enemy_arc_wisp", ZoneOverride = 2 }
                }
            });
            _encounters.Add(new EncounterDefinition
            {
                Id = "enc_act3_boss", DisplayName = "霆狱圣殿", ActIndex = 2, IsBoss = true,
                InitialZones = new[] { ZoneTerrain.Neutral, ZoneTerrain.Charged, ZoneTerrain.Wet },
                Spawns = new List<EnemySpawnSpec> { new EnemySpawnSpec { EnemyId = "boss_thunder_warden", ZoneOverride = 1 } }
            });

            // Act 3 · 风之回廊 —— 天穹领主
            _encounters.Add(new EncounterDefinition
            {
                Id = "enc_act4_n1", DisplayName = "裂空风径", ActIndex = 3,
                InitialZones = new[] { ZoneTerrain.Neutral, ZoneTerrain.Frost, ZoneTerrain.Neutral },
                Spawns = new List<EnemySpawnSpec>
                {
                    new EnemySpawnSpec { EnemyId = "enemy_wind_sprite", ZoneOverride = 1 },
                    new EnemySpawnSpec { EnemyId = "enemy_gale_harpy", ZoneOverride = 2 }
                }
            });
            _encounters.Add(new EncounterDefinition
            {
                Id = "enc_act4_e1", DisplayName = "天穹风哨", ActIndex = 3, IsElite = true,
                InitialZones = new[] { ZoneTerrain.Frost, ZoneTerrain.Neutral, ZoneTerrain.Neutral },
                Spawns = new List<EnemySpawnSpec>
                {
                    new EnemySpawnSpec { EnemyId = "enemy_wind_ranger", ZoneOverride = 1 },
                    new EnemySpawnSpec { EnemyId = "enemy_gale_harpy", ZoneOverride = 2 }
                }
            });
            _encounters.Add(new EncounterDefinition
            {
                Id = "enc_act4_boss", DisplayName = "天穹之巅", ActIndex = 3, IsBoss = true,
                InitialZones = new[] { ZoneTerrain.Neutral, ZoneTerrain.Frost, ZoneTerrain.Neutral },
                Spawns = new List<EnemySpawnSpec> { new EnemySpawnSpec { EnemyId = "boss_sky_warden", ZoneOverride = 1 } }
            });

            // Act 4 · 岩之回廊 —— 地脉领主
            _encounters.Add(new EncounterDefinition
            {
                Id = "enc_act5_n1", DisplayName = "砾岩山道", ActIndex = 4,
                InitialZones = new[] { ZoneTerrain.Neutral, ZoneTerrain.Neutral, ZoneTerrain.Neutral },
                Spawns = new List<EnemySpawnSpec>
                {
                    new EnemySpawnSpec { EnemyId = "enemy_stone_grunt", ZoneOverride = 0 },
                    new EnemySpawnSpec { EnemyId = "enemy_gale_harpy", ZoneOverride = 2 }
                }
            });
            _encounters.Add(new EncounterDefinition
            {
                Id = "enc_act5_e1", DisplayName = "山岳巨像", ActIndex = 4, IsElite = true,
                InitialZones = new[] { ZoneTerrain.Frost, ZoneTerrain.Neutral, ZoneTerrain.Neutral },
                Spawns = new List<EnemySpawnSpec>
                {
                    new EnemySpawnSpec { EnemyId = "enemy_rock_colossus", ZoneOverride = 0 },
                    new EnemySpawnSpec { EnemyId = "enemy_stone_grunt", ZoneOverride = 1 }
                }
            });
            _encounters.Add(new EncounterDefinition
            {
                Id = "enc_act5_boss", DisplayName = "地脉王座", ActIndex = 4, IsBoss = true,
                InitialZones = new[] { ZoneTerrain.Frost, ZoneTerrain.Neutral, ZoneTerrain.Neutral },
                Spawns = new List<EnemySpawnSpec> { new EnemySpawnSpec { EnemyId = "boss_terrain_lord", ZoneOverride = 0 } }
            });

            // Act 5 · 暗之回廊 —— 终焉之主
            _encounters.Add(new EncounterDefinition
            {
                Id = "enc_act6_n1", DisplayName = "噬影暗径", ActIndex = 5,
                InitialZones = new[] { ZoneTerrain.Neutral, ZoneTerrain.Toxic, ZoneTerrain.Neutral },
                Spawns = new List<EnemySpawnSpec>
                {
                    new EnemySpawnSpec { EnemyId = "enemy_shadow_cultist", ZoneOverride = 2 },
                    new EnemySpawnSpec { EnemyId = "enemy_arc_wisp", ZoneOverride = 1 }
                }
            });
            _encounters.Add(new EncounterDefinition
            {
                Id = "enc_act6_e1", DisplayName = "暮影渊门", ActIndex = 5, IsElite = true,
                InitialZones = new[] { ZoneTerrain.Frost, ZoneTerrain.Neutral, ZoneTerrain.Toxic },
                Spawns = new List<EnemySpawnSpec>
                {
                    new EnemySpawnSpec { EnemyId = "enemy_dusk_knight", ZoneOverride = 0 },
                    new EnemySpawnSpec { EnemyId = "enemy_shadow_cultist", ZoneOverride = 2 }
                }
            });
            _encounters.Add(new EncounterDefinition
            {
                Id = "enc_act6_boss", DisplayName = "终焉之门", ActIndex = 5, IsBoss = true,
                InitialZones = new[] { ZoneTerrain.Neutral, ZoneTerrain.Toxic, ZoneTerrain.Charged },
                Spawns = new List<EnemySpawnSpec> { new EnemySpawnSpec { EnemyId = "boss_final_sovereign", ZoneOverride = 1 } }
            });
        }
    }
}
