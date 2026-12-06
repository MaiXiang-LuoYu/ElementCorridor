// ============================================================
// RunSession.cs -- Complete Single-Player Roguelite Run Manager
// Pure C# (zero Unity deps): Staff Select -> 6-Layer x 6-Act Branching Doors
// -> Battle / Reward / Relay Shop / Forge Campfire / Events -> Layer Boss
// -> Talent Draft + Next Layer / Rest -> Layer 6 Clear = Corridor Core Relic.
// ============================================================
using System;
using System.Collections.Generic;

namespace ElementCorridor.Domain
{
    public sealed class RunSession
    {
        // 六面世界幕名（火/水/雷/风/岩/暗），与前端 ACT_NAMES 保持一致
        private static readonly string[] ACT_NAMES =
        {
            "火之回廊", "水之回廊", "雷之回廊", "风之回廊", "岩之回廊", "暗之回廊"
        };

        private readonly MvpCatalog _catalog;
        private readonly BattleEngine _battleEngine;
        private readonly PreviewSimulator _previewSim;
        private RunMetaState _meta;
        private RunState _run;
        private int _nextMasterCardId = 1;

        public MvpCatalog Catalog { get { return _catalog; } }
        public BattleEngine Battle { get { return _battleEngine; } }
        public PreviewSimulator Preview { get { return _previewSim; } }
        public RunMetaState Meta { get { return _meta; } }
        public RunState Run { get { return _run; } }

        public bool HasResumableRun
        {
            get { return _run != null && _run.Screen != RunScreen.MainMenu && _run.Screen != RunScreen.RunEnd; }
        }

        public RunSnapshot CaptureSnapshot()
        {
            if (!HasResumableRun) return null;
            SavedBattleState battle = _run.Screen == RunScreen.Battle && _battleEngine.State != null
                ? _battleEngine.State.ToSaved()
                : null;
            return new RunSnapshot
            {
                Run = _run.CloneForSave(),
                Battle = battle,
                RunRngState = _run.Rng != null ? _run.Rng.State : _run.Seed,
                BattleRngState = battle != null && _battleEngine.State != null && _battleEngine.State.Rng != null
                    ? _battleEngine.State.Rng.State
                    : 0u,
                NextMasterCardId = _nextMasterCardId
            };
        }

        public bool RestoreSnapshot(RunSnapshot snapshot)
        {
            if (snapshot == null || snapshot.Run == null) return false;
            _run = snapshot.Run;
            _run.Rng = new SeededRng(snapshot.RunRngState);
            _nextMasterCardId = snapshot.NextMasterCardId;
            if (snapshot.Battle != null)
                _battleEngine.RestoreState(BattleState.FromSaved(snapshot.Battle, snapshot.BattleRngState), snapshot.BattleRngState);
            return true;
        }

        public RunSession(MvpCatalog catalog, RunMetaState meta = null)
        {
            _catalog = catalog ?? new MvpCatalog();
            _battleEngine = new BattleEngine(_catalog);
            _previewSim = new PreviewSimulator(_catalog);
            _meta = meta ?? new RunMetaState();
            _run = new RunState { Screen = RunScreen.MainMenu };
        }

        public bool UnlockStaff(string staffId, out string message)
        {
            StaffDefinition st = _catalog.GetStaff(staffId);
            if (st == null) { message = "未找到法杖"; return false; }
            if (_meta.UnlockedStaffIds.Contains(staffId)) { message = "已解锁"; return false; }
            if (_meta.Ash < st.AshUnlockCost) { message = "余烬不足"; return false; }
            _meta.Ash -= st.AshUnlockCost;
            _meta.UnlockedStaffIds.Add(staffId);
            message = "已解锁「" + st.DisplayName + "」";
            return true;
        }

        public bool StartPrologueBattle()
        {
            StaffDefinition staff = _catalog.GetStaff("staff_frost_prism");
            _run = new RunState
            {
                Screen = RunScreen.Battle,
                IsPrologue = true,
                PrologueStep = 0,
                StaffId = staff.Id,
                Seed = 20260101u,
                Rng = new SeededRng(20260101u),
                LayerIndex = 1,
                ActIndex = 0,
                StepIndex = 0,
                Coins = 50,
                PlayerHp = 80,
                PlayerMaxHp = 80,
                LastNotice = "序章 · 坍塌的长廊"
            };

            // Hand-crafted deterministic deck so Turn 1 hand ALWAYS teaches Push -> Clash -> Thunder Conduction!
            // Note: Draw pops from end of DrawPile, and StartBattle shuffles normalCards unless Innate,
            // so we build exact 5-card deck for Turn 1 -> guaranteed all 5 appear in Turn 1 hand!
            _nextMasterCardId = 1;
            string[] prologueCards = new[]
            {
                "card_wind_push",
                "card_ice_clash",
                "card_thunder_arc",
                "card_fire_spark",
                "card_fire_ward"
            };
            for (int i = 0; i < prologueCards.Length; i++)
            {
                _run.MasterDeck.Add(new CardInstance { InstanceId = _nextMasterCardId++, CardId = prologueCards[i] });
            }

            var enc = new EncounterDefinition
            {
                Id = "enc_prologue",
                DisplayName = "序章 · 崩塌回廊入口",
                ActIndex = 0,
                InitialZones = new[] { ZoneTerrain.Scorched, ZoneTerrain.Neutral, ZoneTerrain.Neutral },
                Spawns = new List<EnemySpawnSpec>
                {
                    new EnemySpawnSpec { EnemyId = "enemy_lava_guard", ZoneOverride = 0 },
                    new EnemySpawnSpec { EnemyId = "enemy_fire_imp", ZoneOverride = 1 }
                }
            };

            _battleEngine.StartBattle(enc, staff, _run.MasterDeck, 80, 80, null, 20260101u, 1, null);
            // Tune prologue enemy HPs & pre-apply Burn on Imp so the 3-step showcase feels exhilarating!
            if (_battleEngine.State.Enemies.Count >= 2)
            {
                _battleEngine.State.Enemies[0].Hp = 32;
                _battleEngine.State.Enemies[0].MaxHp = 32;
                _battleEngine.State.Enemies[0].Armor = 2;
                _battleEngine.State.Enemies[1].Hp = 24;
                _battleEngine.State.Enemies[1].MaxHp = 24;
                _battleEngine.State.Enemies[1].Marks[MarkType.Burn] = 2;
                // Place both in Zone 1 after guard gets pushed so Zone 1 Mist/Wet + Thunder hits BOTH!
                _battleEngine.State.Zones[1].Terrain = ZoneTerrain.Scorched;
                _battleEngine.State.Zones[1].RemainingTurns = 3;
            }
            _battleEngine.State.Player.MaxAp = 4;
            _battleEngine.State.Player.Ap = 4;
            return true;
        }

        public void CompletePrologue(bool skipped)
        {
            _meta.PrologueCompleted = true;
            if (!_meta.UnlockedMemories.Contains("mem_awakening"))
                _meta.UnlockedMemories.Add("mem_awakening");
            if (!skipped)
            {
                _meta.Ash += 15;
            }
            _run.IsPrologue = false;
            _run.Screen = RunScreen.MainMenu;
        }

        public bool StartNewRun(string staffId, uint seed, out string error)
        {
            error = null;
            StaffDefinition staff = _catalog.GetStaff(staffId);
            if (staff == null) { error = "无效的法杖 ID"; return false; }
            if (!_meta.UnlockedStaffIds.Contains(staffId)) { error = "该法杖尚未解锁"; return false; }

            uint finalSeed = seed == 0u ? (uint)(Environment.TickCount & 0x7FFFFFFF) + 1u : seed;

            _run = new RunState
            {
                Screen = RunScreen.CorridorMap,
                StaffId = staff.Id,
                Seed = finalSeed,
                Rng = new SeededRng(finalSeed),
                LayerIndex = 1,
                ActIndex = 0,
                StepIndex = 0,
                Coins = 65,
                PlayerHp = staff.StartingMaxHp,
                PlayerMaxHp = staff.StartingMaxHp,
                LastNotice = "踏入第 1 层 · 第 1 幕 · " + ACT_NAMES[0]
            };

            _nextMasterCardId = 1;
            for (int i = 0; i < staff.StarterDeckCardIds.Count; i++)
            {
                _run.MasterDeck.Add(new CardInstance
                {
                    InstanceId = _nextMasterCardId++,
                    CardId = staff.StarterDeckCardIds[i],
                    Upgraded = false
                });
            }

            GenerateDoorsForCurrentStep();
            return true;
        }

        private void GenerateDoorsForCurrentStep()
        {
            _run.CurrentDoors.Clear();
            int act = _run.ActIndex;
            int step = _run.StepIndex;
            var actEncs = _catalog.GetEncountersForAct(act);
            EncounterDefinition normalEnc = actEncs.Count > 0 ? actEncs[0] : null;
            EncounterDefinition eliteEnc = actEncs.Count > 1 ? actEncs[1] : normalEnc;
            EncounterDefinition bossEnc = actEncs.Count > 2 ? actEncs[2] : eliteEnc;

            // Step 4 = Boss Gate!
            if (step >= 4)
            {
                _run.CurrentDoors.Add(new CorridorDoorOption
                {
                    DoorIndex = 0,
                    Kind = NodeKind.Boss,
                    Title = "守关领主 · " + (bossEnc != null ? bossEnc.DisplayName : "终焉之门"),
                    Subtitle = _run.ActIndex >= ACT_NAMES.Length - 1
                        ? "击败后选择天赋并深入下一层"
                        : "击败后全额回血并进入下一幕",
                    PreviewTerrain = bossEnc != null ? bossEnc.InitialZones[0] : ZoneTerrain.Neutral,
                    EncounterId = bossEnc != null ? bossEnc.Id : ""
                });
                return;
            }

            // Step 0: 2 Normal battles with distinct terrain previews
            if (step == 0)
            {
                ZoneTerrain tA = RandomTerrain();
                ZoneTerrain tB = RandomTerrain();
                if (tB == tA) tB = ZoneTerrain.Neutral;
                _run.CurrentDoors.Add(new CorridorDoorOption
                {
                    DoorIndex = 0,
                    Kind = NodeKind.Battle,
                    Title = normalEnc.DisplayName,
                    Subtitle = "常规战 · 掉落晶币与卡牌",
                    PreviewTerrain = tA,
                    EncounterId = normalEnc.Id
                });
                _run.CurrentDoors.Add(new CorridorDoorOption
                {
                    DoorIndex = 1,
                    Kind = NodeKind.Battle,
                    Title = normalEnc.DisplayName + "（侧廊）",
                    Subtitle = "常规战 · 不同地脉起手",
                    PreviewTerrain = tB,
                    EncounterId = normalEnc.Id
                });
                return;
            }

            // Step 1: Event vs Battle vs Shop
            if (step == 1)
            {
                _run.CurrentDoors.Add(new CorridorDoorOption
                {
                    DoorIndex = 0,
                    Kind = NodeKind.Event,
                    Title = "地脉奇遇",
                    Subtitle = "未知回廊事件 · 风险与机遇并存",
                    PreviewTerrain = ZoneTerrain.Neutral
                });
                _run.CurrentDoors.Add(new CorridorDoorOption
                {
                    DoorIndex = 1,
                    Kind = NodeKind.Battle,
                    Title = normalEnc.DisplayName,
                    Subtitle = "常规战 · 稳健攒牌与晶币",
                    PreviewTerrain = RandomTerrain(),
                    EncounterId = normalEnc.Id
                });
                _run.CurrentDoors.Add(new CorridorDoorOption
                {
                    DoorIndex = 2,
                    Kind = NodeKind.Shop,
                    Title = "回廊驿站",
                    Subtitle = "购买卡牌、回廊核心或烧牌精简",
                    PreviewTerrain = ZoneTerrain.Neutral
                });
                return;
            }

            // Step 2: Elite (High Reward + Core!) vs Event vs Safe Battle
            if (step == 2)
            {
                _run.CurrentDoors.Add(new CorridorDoorOption
                {
                    DoorIndex = 0,
                    Kind = NodeKind.Elite,
                    Title = "精英 · " + eliteEnc.DisplayName,
                    Subtitle = "高危精英战 · 必掉 1 枚「回廊核心」与丰厚晶币",
                    PreviewTerrain = eliteEnc.InitialZones[0],
                    EncounterId = eliteEnc.Id
                });
                _run.CurrentDoors.Add(new CorridorDoorOption
                {
                    DoorIndex = 1,
                    Kind = NodeKind.Event,
                    Title = "神秘裂隙",
                    Subtitle = "奇遇事件 · 避开硬仗寻找变数",
                    PreviewTerrain = ZoneTerrain.Neutral
                });
                _run.CurrentDoors.Add(new CorridorDoorOption
                {
                    DoorIndex = 2,
                    Kind = NodeKind.Shop,
                    Title = "回廊驿站",
                    Subtitle = "花晶币补强构筑或删牌",
                    PreviewTerrain = ZoneTerrain.Neutral
                });
                return;
            }

            // Step 3 (Pre-Boss): Forge Campfire vs Shop
            _run.CurrentDoors.Add(new CorridorDoorOption
            {
                DoorIndex = 0,
                Kind = NodeKind.Campfire,
                Title = "熔炉营地",
                Subtitle = "休整回血 / 锻造升级卡牌 / 拓印初始地脉",
                PreviewTerrain = ZoneTerrain.Neutral
            });
            _run.CurrentDoors.Add(new CorridorDoorOption
            {
                DoorIndex = 1,
                Kind = NodeKind.Shop,
                Title = "领主前驿站",
                Subtitle = "决战前最后一次购牌、购核心与删牌",
                PreviewTerrain = ZoneTerrain.Neutral
            });
        }

        private ZoneTerrain RandomTerrain()
        {
            ZoneTerrain[] pool = new[] { ZoneTerrain.Neutral, ZoneTerrain.Scorched, ZoneTerrain.Wet, ZoneTerrain.Frost, ZoneTerrain.Toxic, ZoneTerrain.Charged };
            return pool[_run.Rng.Range(0, pool.Length)];
        }

        public bool EnterDoor(int doorIndex, out string error)
        {
            error = null;
            if (_run.Screen != RunScreen.CorridorMap) { error = "当前不在廊门选择界面"; return false; }
            if (doorIndex < 0 || doorIndex >= _run.CurrentDoors.Count) { error = "无效廊门"; return false; }

            CorridorDoorOption door = _run.CurrentDoors[doorIndex];
            switch (door.Kind)
            {
                case NodeKind.Battle:
                case NodeKind.Elite:
                case NodeKind.Boss:
                    LaunchEncounter(door);
                    return true;
                case NodeKind.Shop:
                    OpenShop();
                    return true;
                case NodeKind.Campfire:
                    _run.CampfireUsed = false;
                    _run.Screen = RunScreen.Campfire;
                    return true;
                case NodeKind.Event:
                    OpenRandomEvent();
                    return true;
                default:
                    error = "未知节点";
                    return false;
            }
        }

        private void LaunchEncounter(CorridorDoorOption door)
        {
            EncounterDefinition baseEnc = FindEncounter(door.EncounterId);
            var enc = new EncounterDefinition
            {
                Id = baseEnc.Id,
                DisplayName = door.Title,
                ActIndex = baseEnc.ActIndex,
                IsElite = baseEnc.IsElite,
                IsBoss = baseEnc.IsBoss,
                InitialZones = new[] { baseEnc.InitialZones[0], baseEnc.InitialZones[1], baseEnc.InitialZones[2] },
                Spawns = new List<EnemySpawnSpec>(baseEnc.Spawns)
            };

            if (door.PreviewTerrain != ZoneTerrain.Neutral)
                enc.InitialZones[0] = door.PreviewTerrain;
            if (_run.NextBattlePresetTerrain != ZoneTerrain.Neutral)
            {
                enc.InitialZones[0] = _run.NextBattlePresetTerrain;
                _run.NextBattlePresetTerrain = ZoneTerrain.Neutral;
            }

            DeepenEncounter(enc);

            StaffDefinition staff = _catalog.GetStaff(_run.StaffId);
            uint battleSeed = _run.Rng.State ^ (uint)(_run.LayerIndex * 7919 + _run.ActIndex * 997 + _run.StepIndex * 131 + 17);
            _battleEngine.StartBattle(enc, staff, _run.MasterDeck, _run.PlayerHp, _run.PlayerMaxHp,
                _run.OwnedCoreIds, battleSeed, _run.LayerIndex, _run.TalentIds,
                _run.ReactionBonusPct, _run.BonusElementPct + (_meta.RainbowGemObtained ? 20 : 0));
            _run.Screen = RunScreen.Battle;
        }

        // 越深的回廊敌人越多：普通/精英每层 +1（最多 +3），领主战每层 +1（最多 +2）
        private void DeepenEncounter(EncounterDefinition enc)
        {
            int extra = enc.IsBoss ? Math.Min(2, _run.LayerIndex - 1) : Math.Min(3, _run.LayerIndex - 1);
            if (extra <= 0) return;

            var pool = new List<string>();
            var actEncs = _catalog.GetEncountersForAct(enc.ActIndex);
            for (int e = 0; e < actEncs.Count && e < 2; e++)
            {
                var spawns = actEncs[e].Spawns;
                for (int i = 0; i < spawns.Count; i++) pool.Add(spawns[i].EnemyId);
            }
            if (pool.Count == 0) return;

            for (int i = 0; i < extra; i++)
            {
                string id = pool[_run.Rng.Range(0, pool.Count)];
                enc.Spawns.Add(new EnemySpawnSpec { EnemyId = id, ZoneOverride = i % 3 });
            }
        }

        public CommandResult ExecuteBattleCommand(IBattleCommand cmd)
        {
            if (_run.Screen != RunScreen.Battle)
                return CommandResult.Fail("当前不在战斗界面");

            CommandResult res = _battleEngine.Execute(cmd);
            if (!res.Success) return res;

            for (int i = 0; i < res.Events.Count; i++)
            {
                IBattleEvent e = res.Events[i];
                if (e is ChemistryTriggeredEvent || e is ClashEvent || e is ConductionEvent) _run.ChemistryTriggers++;
                else if (e is EchoResonanceEvent) _run.EchoTriggers++;
                else if (e is ActorDiedEvent) _run.EnemiesDefeated++;
            }

            if (_run.IsPrologue)
            {
                // Advance at most one guided tutorial step per command so instructions never skip ahead
                int startStep = _run.PrologueStep;
                for (int i = 0; i < res.Events.Count; i++)
                {
                    if (startStep == 0 && res.Events[i] is ActorMovedEvent) { _run.PrologueStep = 1; break; }
                    if (startStep == 1 && (res.Events[i] is ClashEvent || res.Events[i] is ZoneInfusedEvent)) { _run.PrologueStep = 2; break; }
                    if (startStep == 2 && (res.Events[i] is ConductionEvent || res.Events[i] is ChemistryTriggeredEvent)) { _run.PrologueStep = 3; break; }
                }
            }

            if (_battleEngine.State.Phase == BattlePhase.Victory)
            {
                if (_run.IsPrologue)
                {
                    CompletePrologue(false);
                    return res;
                }
                OnBattleVictory();
            }
            else if (_battleEngine.State.Phase == BattlePhase.Defeat)
            {
                if (_run.IsPrologue)
                {
                    StartPrologueBattle();
                    return res;
                }
                OnBattleDefeat();
            }
            return res;
        }

        public bool UndoBattleStep()
        {
            if (_run.Screen != RunScreen.Battle) return false;
            bool ok = _battleEngine.TryUndo();
            if (ok && _run.IsPrologue && _run.PrologueStep > 0) _run.PrologueStep--;
            return ok;
        }

        // Developer-only: skip the current battle and advance to the next node/act.
        // Bypasses combat, rewards and core rolls; final act boss still grants victory.
        public bool DevSkipBattle(out string error)
        {
            error = null;
            if (_run.Screen != RunScreen.Battle)
            {
                error = "当前不在战斗界面";
                return false;
            }

            if (_run.IsPrologue)
            {
                _run.TotalTurns += _battleEngine.State.Turn;
                CompletePrologue(true);
                return true;
            }

            _run.PlayerHp = _battleEngine.State.Player.Hp;
            _run.PlayerMaxHp = _battleEngine.State.Player.MaxHp;
            _run.TotalTurns += _battleEngine.State.Turn;

            bool isBoss = _run.StepIndex >= 4;
            if (isBoss && _run.ActIndex >= ACT_NAMES.Length - 1)
            {
                // 层底 Boss 跳过 -> 同样进入层间结算
                OnLayerCleared();
                return true;
            }

            AdvanceAfterNode();
            return true;
        }

        // Developer-only: jump straight to the next layer, skipping talents/rest/rewards.
        public bool DevSkipLayer(out string error)
        {
            error = null;
            if (_run.Screen == RunScreen.MainMenu || _run.Screen == RunScreen.RunEnd)
            {
                error = "当前不在旅程中";
                return false;
            }
            if (_run.LayerIndex >= 6)
            {
                // 第六层直接视为通关，保留灵与彩虹宝石的终局演出。
                OnLayerCleared();
                return true;
            }

            _run.PendingTalents.Clear();
            _run.PendingCoreDecision = null;
            _run.PendingReward = null;
            _run.CurrentShop = null;
            _run.CurrentEvent = null;
            // 复用正式层间推进逻辑，确保治疗、天赋触发与门生成一致。
            _run.Screen = RunScreen.LayerTransition;
            return EnterNextLayer(out error);
        }

        private void OnBattleVictory()
        {
            _run.PlayerHp = _battleEngine.State.Player.Hp;
            _run.PlayerMaxHp = _battleEngine.State.Player.MaxHp;
            _run.TotalTurns += _battleEngine.State.Turn;

            bool isBoss = _run.StepIndex >= 4;
            bool isElite = _run.StepIndex == 2;
            if (isBoss && _run.ActIndex < 5)
                UnlockAchievement("ach_act" + (_run.ActIndex + 1));
            if (_run.ChemistryTriggers >= 30)
                UnlockAchievement("ach_reaction");

            if (isBoss && _run.ActIndex >= 5)
            {
                // 本层通关：进入层间结算（选天赋 + 下一层 / 休整）
                OnLayerCleared();
                return;
            }

            int coins = isBoss ? 100 : (isElite ? 65 : 35 + _run.ActIndex * 10);
            if (HasTalent("talent_fortune")) coins = (int)Math.Round(coins * 1.30f);
            if (_run.OwnedCoreIds.Contains("core_gilded_die")) coins = (int)Math.Round(coins * 1.25f);
            var reward = new RewardState
            {
                CoinsGained = coins,
                CoinsClaimed = true,
                SkipCoinBonus = 15
            };
            _run.Coins += coins; // v2.4: non-card rewards are collected automatically

            if (isElite || isBoss)
            {
                string coreId = RollUnownedCore();
                reward.CoreRewardId = coreId;
                if (!string.IsNullOrEmpty(coreId))
                {
                    GrantCore(coreId);
                    reward.CoreClaimed = true;
                }
            }

            var pool = _catalog.GetRewardPoolCards();
            var picked = new HashSet<string>();
            int tries = 0;
            while (reward.CardChoices.Count < 3 && tries < 60)
            {
                tries++;
                CardDefinition c = pool[_run.Rng.Range(0, pool.Count)];
                if (picked.Add(c.Id)) reward.CardChoices.Add(c.Id);
            }

            _run.PendingReward = reward;
            _run.Screen = RunScreen.Reward;
        }

        private void OnBattleDefeat()
        {
            _run.PlayerHp = 0;
            _run.TotalTurns += _battleEngine.State.Turn;
            FinishRun(false);
        }

        private void FinishRun(bool victory, bool fullClear = false)
        {
            _run.Victory = victory;
            _run.Screen = RunScreen.RunEnd;
            int ash = (fullClear ? 200 : (victory ? 60 : 12))
                + _run.ActIndex * 18 + _run.StepIndex * 4 + (_run.LayerIndex - 1) * 20;
            _run.AshEarnedThisRun = ash;
            _meta.Ash += ash;
            _meta.TotalRunsPlayed++;
            int reached = fullClear ? 6 : _run.LayerIndex;
            if (_meta.BestLayerReached < reached) _meta.BestLayerReached = reached;
            UnlockMemoryForRun(fullClear || victory);
            if (fullClear)
            {
                _meta.TotalWins++;
                // v2.4: 灵将 6 枚元素核心融合为彩虹宝石，账号永久生效且只能获取一次
                _meta.RainbowGemObtained = true;
                _meta.CorridorCoreObtained = true; // legacy save compatibility
                // 通关不再让玩家抉择：固定收尾为「带走彩虹宝石 · 继续旅途」。
                _run.EndingChosen = "seal";
                if (!_meta.UnlockedMemories.Contains("mem_ending_seal"))
                    _meta.UnlockedMemories.Add("mem_ending_seal");
                UnlockAchievement("ach_rainbow");
            }
        }

        // ============================================================
        // 六层轮回：层间结算、天赋三选一、营地休整、进入下一层
        // ============================================================
        private void OnLayerCleared()
        {
            if (_run.LayerIndex >= 6)
            {
                UnlockAchievement("ach_act6");
                // 通关第六层：灵将六枚元素核心融合为「彩虹宝石」，并送出秘境
                FinishRun(true, true);
                return;
            }
            _run.PendingTalents = RollTalentChoices();
            _run.LayerRestUsed = false;
            _run.IsLayerRest = false;
            _run.Screen = RunScreen.LayerTransition;
            _run.LastNotice = "第 " + _run.LayerIndex + " 层回廊已贯通 · 选择天赋并决定下一程";
        }

        private List<string> RollTalentChoices()
        {
            var pool = new List<string>();
            var all = TalentCatalog.GetAll();
            for (int i = 0; i < all.Count; i++)
                if (!_run.TalentIds.Contains(all[i].Id)) pool.Add(all[i].Id);
            var result = new List<string>();
            while (result.Count < 3 && pool.Count > 0)
            {
                int idx = _run.Rng.Range(0, pool.Count);
                result.Add(pool[idx]);
                pool.RemoveAt(idx);
            }
            return result;
        }

        public bool PickLayerTalent(int choiceIndex, out string error)
        {
            error = null;
            if (_run.Screen != RunScreen.LayerTransition) { error = "当前不在层间结算"; return false; }
            if (choiceIndex < 0 || choiceIndex >= _run.PendingTalents.Count) { error = "无效的天赋选项"; return false; }
            TalentDefinition def = TalentCatalog.Get(_run.PendingTalents[choiceIndex]);
            if (def == null) { error = "未找到天赋定义"; return false; }
            _run.TalentIds.Add(def.Id);
            if (def.Kind == "MaxHp")
            {
                _run.PlayerMaxHp += def.Value;
                _run.PlayerHp = Math.Min(_run.PlayerMaxHp, _run.PlayerHp + def.Value);
            }
            _run.PendingTalents.Clear();
            _run.LastNotice = "获得天赋「" + def.Name + "」：" + def.Desc;
            return true;
        }

        public bool BeginLayerRest(out string error)
        {
            error = null;
            if (_run.Screen != RunScreen.LayerTransition) { error = "当前不在层间结算"; return false; }
            if (_run.PendingTalents.Count > 0) { error = "请先选择一项天赋"; return false; }
            if (_run.LayerRestUsed) { error = "本层休整机会已用完"; return false; }
            _run.LayerRestUsed = true;
            _run.IsLayerRest = true;
            _run.CampfireUsed = false;
            _run.Screen = RunScreen.Campfire;
            return true;
        }

        public bool EnterNextLayer(out string error)
        {
            error = null;
            if (_run.Screen != RunScreen.LayerTransition) { error = "当前不在层间结算"; return false; }
            if (_run.PendingTalents.Count > 0) { error = "请先选择一项天赋"; return false; }
            if (_run.LayerIndex >= 6) { error = "已抵达最深回廊"; return false; }

            _run.LayerIndex++;
            _run.ActIndex = 0;
            _run.StepIndex = 0;
            int healPct = HasTalent("talent_mending") ? 75 : 50;
            _run.PlayerHp = Math.Min(_run.PlayerMaxHp, _run.PlayerHp + (int)Math.Round(_run.PlayerMaxHp * healPct / 100f));
            _run.IsLayerRest = false;
            _run.LayerRestUsed = false;
            _run.PendingReward = null;
            _run.CurrentShop = null;
            _run.CurrentEvent = null;
            _run.NextBattlePresetTerrain = ZoneTerrain.Neutral;

            // 层开始类天赋：构筑大师补牌、遗物猎手补核心
            for (int i = 0; i < _run.TalentIds.Count; i++)
            {
                string tid = _run.TalentIds[i];
                if (tid == "talent_draftsman")
                {
                    var pool = _catalog.GetRewardPoolCards();
                    CardDefinition c = pool[_run.Rng.Range(0, pool.Count)];
                    _run.MasterDeck.Add(new CardInstance { InstanceId = _nextMasterCardId++, CardId = c.Id, Upgraded = false });
                }
                else if (tid == "talent_relic")
                {
                    string cid = RollUnownedCore();
                    if (!string.IsNullOrEmpty(cid)) GrantCore(cid);
                }
            }

            _run.Screen = RunScreen.CorridorMap;
            _run.LastNotice = "深入第 " + _run.LayerIndex + " 层 · 第 1 幕 " + ACT_NAMES[0] + "（生命已恢复）";
            GenerateDoorsForCurrentStep();
            return true;
        }

        private bool HasTalent(string id)
        {
            for (int i = 0; i < _run.TalentIds.Count; i++)
                if (_run.TalentIds[i] == id) return true;
            return false;
        }

        private void UnlockMemoryForRun(bool victory)
        {
            if (_meta.UnlockedMemories == null) _meta.UnlockedMemories = new List<string>();
            if (!_meta.UnlockedMemories.Contains("mem_first_ash"))
                _meta.UnlockedMemories.Add("mem_first_ash");
            if (_run.ActIndex >= 1 && !_meta.UnlockedMemories.Contains("mem_cinder_oath"))
                _meta.UnlockedMemories.Add("mem_cinder_oath");
            if (_run.ActIndex >= 2 && !_meta.UnlockedMemories.Contains("mem_thunder_truth"))
                _meta.UnlockedMemories.Add("mem_thunder_truth");
            // 六幕叙事：后续世界依次揭示真相
            if (_run.ActIndex >= 3 && !_meta.UnlockedMemories.Contains("mem_sky_veil"))
                _meta.UnlockedMemories.Add("mem_sky_veil");
            if (_run.ActIndex >= 4 && !_meta.UnlockedMemories.Contains("mem_terrain_root"))
                _meta.UnlockedMemories.Add("mem_terrain_root");
            if (victory && !_meta.UnlockedMemories.Contains("mem_sovereign_revelation"))
                _meta.UnlockedMemories.Add("mem_sovereign_revelation");
        }

        public bool ClaimRewardCoins()
        {
            if (_run.Screen != RunScreen.Reward || _run.PendingReward == null || _run.PendingReward.CoinsClaimed) return false;
            _run.Coins += _run.PendingReward.CoinsGained;
            _run.PendingReward.CoinsClaimed = true;
            return true;
        }

        public bool ClaimRewardCore()
        {
            if (_run.Screen != RunScreen.Reward || _run.PendingReward == null || _run.PendingReward.CoreClaimed || string.IsNullOrEmpty(_run.PendingReward.CoreRewardId))
                return false;
            GrantCore(_run.PendingReward.CoreRewardId);
            _run.PendingReward.CoreClaimed = true;
            return true;
        }

        public bool PickRewardCard(int choiceIndex)
        {
            if (_run.Screen != RunScreen.Reward || _run.PendingReward == null || _run.PendingReward.CardChosen) return false;
            if (choiceIndex < 0 || choiceIndex >= _run.PendingReward.CardChoices.Count) return false;

            string cardId = _run.PendingReward.CardChoices[choiceIndex];
            _run.MasterDeck.Add(new CardInstance { InstanceId = _nextMasterCardId++, CardId = cardId, Upgraded = false });
            _run.PendingReward.CardChosen = true;
            return true;
        }

        public bool SkipRewardCard()
        {
            if (_run.Screen != RunScreen.Reward || _run.PendingReward == null || _run.PendingReward.CardChosen) return false;
            _run.Coins += _run.PendingReward.SkipCoinBonus;
            _run.PendingReward.CardChosen = true;
            return true;
        }

        public bool LeaveReward()
        {
            if (_run.Screen != RunScreen.Reward) return false;
            if (_run.PendingReward != null && !_run.PendingReward.CoinsClaimed) ClaimRewardCoins();
            if (_run.PendingReward != null && !_run.PendingReward.CoreClaimed && !string.IsNullOrEmpty(_run.PendingReward.CoreRewardId)) ClaimRewardCore();
            _run.PendingReward = null;
            AdvanceAfterNode();
            return true;
        }

        private void OpenShop()
        {
            var shop = new ShopState
            {
                RemoveCardPrice = 55 + _run.CardsRemovedCount * 25,
                RefreshPrice = 40
            };
            PopulateShopOffers(shop);
            _run.CurrentShop = shop;
            _run.Screen = RunScreen.Shop;
        }

        private void PopulateShopOffers(ShopState shop)
        {
            shop.Cards.Clear();
            shop.Cores.Clear();
            var pool = _catalog.GetRewardPoolCards();
            var used = new HashSet<string>();
            int tries = 0;
            while (shop.Cards.Count < 5 && tries < 80)
            {
                tries++;
                CardDefinition c = pool[_run.Rng.Range(0, pool.Count)];
                if (!used.Add(c.Id)) continue;
                bool upg = _run.ActIndex >= 1 && _run.Rng.Range(0, 100) < 25;
                int price = c.CoinPrice + (upg ? 25 : 0);
                shop.Cards.Add(new ShopCardOffer { OfferIndex = shop.Cards.Count, CardId = c.Id, Upgraded = upg, Price = price });
            }

            for (int k = 0; k < 2; k++)
            {
                string cid = RollUnownedCore(shop.Cores);
                if (!string.IsNullOrEmpty(cid))
                {
                    CorridorCoreDefinition def = _catalog.GetCore(cid);
                    shop.Cores.Add(new ShopCoreOffer { OfferIndex = shop.Cores.Count, CoreId = cid, Price = def.CoinPrice });
                }
            }
        }

        public bool BuyShopCard(int offerIndex, out string msg)
        {
            msg = "";
            if (_run.Screen != RunScreen.Shop || _run.CurrentShop == null) { msg = "不在商店"; return false; }
            if (offerIndex < 0 || offerIndex >= _run.CurrentShop.Cards.Count) { msg = "无效商品"; return false; }
            ShopCardOffer offer = _run.CurrentShop.Cards[offerIndex];
            if (offer.Sold) { msg = "已售罄"; return false; }
            if (_run.Coins < offer.Price) { msg = "晶币不足"; return false; }

            _run.Coins -= offer.Price;
            offer.Sold = true;
            _run.MasterDeck.Add(new CardInstance { InstanceId = _nextMasterCardId++, CardId = offer.CardId, Upgraded = offer.Upgraded });
            msg = "已购入卡牌";
            return true;
        }

        public bool BuyShopCore(int offerIndex, out string msg)
        {
            msg = "";
            if (_run.Screen != RunScreen.Shop || _run.CurrentShop == null) { msg = "不在商店"; return false; }
            if (offerIndex < 0 || offerIndex >= _run.CurrentShop.Cores.Count) { msg = "无效核心"; return false; }
            ShopCoreOffer offer = _run.CurrentShop.Cores[offerIndex];
            if (offer.Sold) { msg = "已售罄"; return false; }
            if (_run.Coins < offer.Price) { msg = "晶币不足"; return false; }

            _run.Coins -= offer.Price;
            offer.Sold = true;
            GrantCore(offer.CoreId);
            msg = _run.PendingCoreDecision != null ? "核心已满，请选择替换或熔炼" : "已装配回廊核心";
            return true;
        }

        public bool BurnDeckCardInShop(int cardInstanceId, out string msg)
        {
            msg = "";
            if (_run.Screen != RunScreen.Shop || _run.CurrentShop == null) { msg = "不在商店"; return false; }
            if (_run.CurrentShop.RemovedCardHere) { msg = "本驿站已使用过烬炉删牌"; return false; }
            if (_run.MasterDeck.Count <= 5) { msg = "牌组至少保留 5 张"; return false; }
            if (_run.Coins < _run.CurrentShop.RemoveCardPrice) { msg = "晶币不足"; return false; }

            int idx = _run.MasterDeck.FindIndex(c => c.InstanceId == cardInstanceId);
            if (idx < 0) { msg = "未找到该牌"; return false; }

            _run.Coins -= _run.CurrentShop.RemoveCardPrice;
            _run.MasterDeck.RemoveAt(idx);
            _run.CurrentShop.RemovedCardHere = true;
            _run.CardsRemovedCount++;
            if (_run.OwnedCoreIds.Contains("core_ash_furnace"))
            {
                _run.PlayerMaxHp += 4;
                _run.PlayerHp += 4;
            }
            msg = "卡牌已化作余烬，牌组更精炼了！";
            return true;
        }

        public bool RefreshShop(out string msg)
        {
            msg = "";
            if (_run.Screen != RunScreen.Shop || _run.CurrentShop == null) { msg = "不在商店"; return false; }
            if (_run.CurrentShop.RefreshedHere) { msg = "本驿站仅可刷新一次"; return false; }
            if (_run.Coins < _run.CurrentShop.RefreshPrice) { msg = "晶币不足"; return false; }

            _run.Coins -= _run.CurrentShop.RefreshPrice;
            _run.CurrentShop.RefreshedHere = true;
            PopulateShopOffers(_run.CurrentShop);
            msg = "商店货架已刷新";
            return true;
        }

        public bool LeaveShop()
        {
            if (_run.Screen != RunScreen.Shop) return false;
            _run.CurrentShop = null;
            AdvanceAfterNode();
            return true;
        }

        public bool UseCampfireRest(out string msg)
        {
            msg = "";
            if (_run.Screen != RunScreen.Campfire || _run.CampfireUsed) { msg = "无法休整"; return false; }
            float pct = HasTalent("talent_mending") ? 0.525f : 0.35f;
            int heal = (int)Math.Round(_run.PlayerMaxHp * pct);
            int before = _run.PlayerHp;
            _run.PlayerHp = Math.Min(_run.PlayerMaxHp, _run.PlayerHp + heal);
            _run.CampfireUsed = true;
            msg = "在熔炉旁调息，回复了 " + (_run.PlayerHp - before) + " 点生命。";
            return true;
        }

        public bool UseCampfireUpgrade(int cardInstanceId, out string msg)
        {
            msg = "";
            if (_run.Screen != RunScreen.Campfire || _run.CampfireUsed) { msg = "无法锻造"; return false; }
            CardInstance ci = _run.MasterDeck.Find(c => c.InstanceId == cardInstanceId);
            if (ci == null || ci.Upgraded) { msg = "该牌不可升级"; return false; }
            CardDefinition def = _catalog.GetCard(ci.CardId);
            if (def == null || def.Category == CardCategory.Curse) { msg = "诅咒不可升级"; return false; }

            ci.Upgraded = true;
            _run.CampfireUsed = true;
            msg = "锻造成功：「" + def.DisplayName + "+」已强化！";
            return true;
        }

        public bool UseCampfireBurn(int cardInstanceId, out string msg)
        {
            msg = "";
            if (_run.Screen != RunScreen.Campfire || _run.CampfireUsed) { msg = "无法熔毁卡牌"; return false; }
            if (_run.MasterDeck.Count <= 5) { msg = "牌组至少保留 5 张"; return false; }

            int idx = _run.MasterDeck.FindIndex(c => c.InstanceId == cardInstanceId);
            if (idx < 0) { msg = "未找到该牌"; return false; }

            CardInstance removed = _run.MasterDeck[idx];
            CardDefinition def = _catalog.GetCard(removed.CardId);
            string name = def != null ? def.DisplayName : removed.CardId;
            _run.MasterDeck.RemoveAt(idx);
            _run.CardsRemovedCount++;
            _run.CampfireUsed = true;
            if (_run.OwnedCoreIds.Contains("core_ash_furnace"))
            {
                _run.PlayerMaxHp += 4;
                _run.PlayerHp += 4;
            }
            msg = "卡牌「" + name + "」已熔毁，牌组更精炼了！";
            return true;
        }

        public bool UseCampfireInfuse(ZoneTerrain terrain, out string msg)
        {
            msg = "";
            if (_run.Screen != RunScreen.Campfire || _run.CampfireUsed) { msg = "无法拓印"; return false; }
            _run.NextBattlePresetTerrain = terrain;
            _run.CampfireUsed = true;
            msg = "已拓印地脉石：下一场战斗前廊起手为 " + terrain;
            return true;
        }

        public bool LeaveCampfire()
        {
            if (_run.Screen != RunScreen.Campfire) return false;
            if (_run.IsLayerRest)
            {
                // 层间休整结束后回到层间结算，不推进关卡
                _run.IsLayerRest = false;
                _run.Screen = RunScreen.LayerTransition;
                return true;
            }
            AdvanceAfterNode();
            return true;
        }

        private void OpenRandomEvent()
        {
            int pick = _run.Rng.Range(0, 14);
            ActiveEventState evt;
            if (pick == 0)
            {
                evt = new ActiveEventState
                {
                    EventId = "evt_arcane_altar",
                    Title = "古廊元素祭坛",
                    Body = "一座刻满六元符文的黑曜石祭坛在暗影中脉动，石台中央悬浮着一枚微光核心。",
                    Choices = new List<EventChoiceSpec>
                    {
                        new EventChoiceSpec { Index = 0, Label = "献祭鲜血（-12 生命）", Hint = "获得 1 枚随机「回廊核心」" },
                        new EventChoiceSpec { Index = 1, Label = "汲取残余晶能", Hint = "获得 55 晶币" },
                        new EventChoiceSpec { Index = 2, Label = "静默绕行", Hint = "回复 8 点生命" }
                    }
                };
            }
            else if (pick == 1)
            {
                evt = new ActiveEventState
                {
                    EventId = "evt_leyline_mirror",
                    Title = "镜像魔泉",
                    Body = "廊道尽头浮现一面静止的水银魔镜，映出你手中法杖的倒影。",
                    Choices = new List<EventChoiceSpec>
                    {
                        new EventChoiceSpec { Index = 0, Label = "投入 1 张基础牌淬炼", Hint = "随机升级牌组中 2 张未升级的卡牌" },
                        new EventChoiceSpec { Index = 1, Label = "凝视镜中裂缝", Hint = "获得 1 张随机高阶牌，生命 -6" },
                        new EventChoiceSpec { Index = 2, Label = "离开魔泉", Hint = "无事发生，安全前行" }
                    }
                };
            }
            else if (pick == 2)
            {
                evt = new ActiveEventState
                {
                    EventId = "evt_ember_peddler",
                    Title = "盲眼灰烬行商",
                    Body = "披着焦黑斗篷的行商盘坐在石柱阴影下，提灯里燃烧着青色鬼火。",
                    Choices = new List<EventChoiceSpec>
                    {
                        new EventChoiceSpec { Index = 0, Label = "以 45 晶币换取秘术", Hint = "获得 1 张已升级的随机卡牌", Enabled = _run.Coins >= 45 },
                        new EventChoiceSpec { Index = 1, Label = "请他焚毁一张累赘", Hint = "免费移除牌组中 1 张最旧的普通牌" },
                        new EventChoiceSpec { Index = 2, Label = "告辞", Hint = "获得 20 晶币赠礼" }
                    }
                };
            }
            else if (pick == 3)
            {
                evt = new ActiveEventState
                {
                    EventId = "evt_storm_shrine",
                    Title = "回响共鸣碑",
                    Body = "三块悬空的晶石正在同步共振，空气中弥漫着臭氧与松香的气息。",
                    Choices = new List<EventChoiceSpec>
                    {
                        new EventChoiceSpec { Index = 0, Label = "调谐自身血脉", Hint = "最大生命 +8 并回复 8 点生命" },
                        new EventChoiceSpec { Index = 1, Label = "铭刻雷域地脉", Hint = "下场战斗前廊起手为「雷域」并获 35 晶币" }
                    }
                };
            }
            else if (pick == 4)
            {
                evt = new ActiveEventState
                {
                    EventId = "evt_gem_surveyor",
                    Title = "宝石勘测者的残卷",
                    Body = "一卷被风沙磨旧的勘测笔记摊开在石台上，边缘写满关于『感知宝石』的推演。",
                    Choices = new List<EventChoiceSpec>
                    {
                        new EventChoiceSpec { Index = 0, Label = "支付 30 晶币抄录残卷", Hint = "本局元素伤害 +10%", Enabled = _run.Coins >= 30 },
                        new EventChoiceSpec { Index = 1, Label = "按残卷指引调息", Hint = "回复 12 点生命" },
                        new EventChoiceSpec { Index = 2, Label = "把残卷卖给收藏家", Hint = "获得 24 晶币" }
                    }
                };
            }
            else if (pick == 5)
            {
                evt = new ActiveEventState
                {
                    EventId = "evt_reaction_primer",
                    Title = "引信走廊",
                    Body = "整条廊道铺满干燥的引信粉，墙上的元素符号像在等待一次点燃。",
                    Choices = new List<EventChoiceSpec>
                    {
                        new EventChoiceSpec { Index = 0, Label = "点燃引信", Hint = "元素反应伤害 +10%" },
                        new EventChoiceSpec { Index = 1, Label = "取走一枚引信徽章", Hint = "升级 1 张随机卡牌" },
                        new EventChoiceSpec { Index = 2, Label = "冒险搜集粉末", Hint = "生命 -8，获得 45 晶币" }
                    }
                };
            }
            else if (pick == 6)
            {
                evt = new ActiveEventState
                {
                    EventId = "evt_quiet_spring",
                    Title = "静泉回响",
                    Body = "一泓不发声音的泉水嵌在廊壁中，水面映出你尚未走过的路。",
                    Choices = new List<EventChoiceSpec>
                    {
                        new EventChoiceSpec { Index = 0, Label = "掬水而饮", Hint = "回复 30% 最大生命" },
                        new EventChoiceSpec { Index = 1, Label = "以泉水淬体", Hint = "最大生命 +10 并回复 10" },
                        new EventChoiceSpec { Index = 2, Label = "投入一枚晶币许愿", Hint = "支付 15 晶币，回复 20 生命", Enabled = _run.Coins >= 15 }
                    }
                };
            }
            else if (pick == 7)
            {
                evt = new ActiveEventState
                {
                    EventId = "evt_merchant_cart",
                    Title = "游商手推车",
                    Body = "一辆堆满法器与杂货的手推车横在路中，蒙面商人用指节敲了敲柜台。",
                    Choices = new List<EventChoiceSpec>
                    {
                        new EventChoiceSpec { Index = 0, Label = "购买封存核心", Hint = "支付 110 晶币，获得 1 枚随机核心", Enabled = _run.Coins >= 110 },
                        new EventChoiceSpec { Index = 1, Label = "购买强化卷轴", Hint = "支付 55 晶币，获得 1 张已升级卡牌", Enabled = _run.Coins >= 55 },
                        new EventChoiceSpec { Index = 2, Label = "卖出最旧的普通牌", Hint = "获得 30 晶币" }
                    }
                };
            }
            else if (pick == 8)
            {
                evt = new ActiveEventState
                {
                    EventId = "evt_duplicate_echo",
                    Title = "复响石碑",
                    Body = "石碑会把你刚刚说过的话原样念回来，只是每次都多出一道陌生的尾音。",
                    Choices = new List<EventChoiceSpec>
                    {
                        new EventChoiceSpec { Index = 0, Label = "回应尾音", Hint = "获得 1 枚随机回廊核心" },
                        new EventChoiceSpec { Index = 1, Label = "记录回声", Hint = "获得 1 张随机卡牌" },
                        new EventChoiceSpec { Index = 2, Label = "用回声换取路费", Hint = "获得 20 晶币" }
                    }
                };
            }
            else if (pick == 9)
            {
                evt = new ActiveEventState
                {
                    EventId = "evt_forgotten_forge",
                    Title = "废弃熔炉",
                    Body = "炉火早已熄灭，但炉膛里仍有余温，像在等最后一次锻打。",
                    Choices = new List<EventChoiceSpec>
                    {
                        new EventChoiceSpec { Index = 0, Label = "以血为炭重新点火", Hint = "生命 -10，升级 2 张卡牌" },
                        new EventChoiceSpec { Index = 1, Label = "熔掉最旧的牌", Hint = "移除 1 张牌，最大生命 +6" },
                        new EventChoiceSpec { Index = 2, Label = "在炉边休息", Hint = "回复 18 点生命" }
                    }
                };
            }
            else if (pick == 10)
            {
                evt = new ActiveEventState
                {
                    EventId = "evt_leyline_merchant",
                    Title = "地脉贩子",
                    Body = "一个背着虹色管道的商贩声称，他能把你想要的地形直接塞进下一场战斗。",
                    Choices = new List<EventChoiceSpec>
                    {
                        new EventChoiceSpec { Index = 0, Label = "购买雷域地脉", Hint = "支付 20 晶币，下场战斗前廊为雷域", Enabled = _run.Coins >= 20 },
                        new EventChoiceSpec { Index = 1, Label = "出售一段地脉", Hint = "最大生命 -4，获得 45 晶币" },
                        new EventChoiceSpec { Index = 2, Label = "婉拒并休息", Hint = "回复 12 点生命" }
                    }
                };
            }
            else if (pick == 11)
            {
                evt = new ActiveEventState
                {
                    EventId = "evt_starlit_crossroads",
                    Title = "星照岔路",
                    Body = "三条廊道在星图下分叉。每颗星都像一颗尚未命名的宝石。",
                    Choices = new List<EventChoiceSpec>
                    {
                        new EventChoiceSpec { Index = 0, Label = "追随最亮的那颗星", Hint = "最大生命 +12" },
                        new EventChoiceSpec { Index = 1, Label = "收集星屑", Hint = "获得 30 晶币，元素伤害 +5%" },
                        new EventChoiceSpec { Index = 2, Label = "在星下扎营", Hint = "回复 20% 最大生命" }
                    }
                };
            }
            else if (pick == 12)
            {
                evt = new ActiveEventState
                {
                    EventId = "evt_prism_well",
                    Title = "棱镜之井",
                    Body = "井底没有水，只有一层缓慢旋转的七色光。每一次注视都让法杖微微发烫。",
                    Choices = new List<EventChoiceSpec>
                    {
                        new EventChoiceSpec { Index = 0, Label = "让反应浸透指尖", Hint = "元素反应伤害 +10%" },
                        new EventChoiceSpec { Index = 1, Label = "让元素浸透视线", Hint = "元素伤害 +8%" },
                        new EventChoiceSpec { Index = 2, Label = "捞起一枚棱镜碎片", Hint = "获得 1 张随机卡牌" }
                    }
                };
            }
            else
            {
                evt = new ActiveEventState
                {
                    EventId = "evt_weary_smith",
                    Title = "疲惫的铁匠",
                    Body = "老铁匠的锤子缺了一角。他说自己已经锻了一百年，却从没打出一柄能留住光的武器。",
                    Choices = new List<EventChoiceSpec>
                    {
                        new EventChoiceSpec { Index = 0, Label = "请他小憩并帮忙锻牌", Hint = "回复 15 生命，升级 1 张卡牌" },
                        new EventChoiceSpec { Index = 1, Label = "支付 35 晶币请他全力一击", Hint = "升级 2 张卡牌", Enabled = _run.Coins >= 35 },
                        new EventChoiceSpec { Index = 2, Label = "陪他喝一杯", Hint = "获得 12 晶币" }
                    }
                };
            }

            _run.CurrentEvent = evt;
            _run.Screen = RunScreen.Event;
        }

        private void HealPlayer(int amount)
        {
            _run.PlayerHp = Math.Min(_run.PlayerMaxHp, _run.PlayerHp + amount);
        }

        private void LoseHp(int amount)
        {
            _run.PlayerHp = Math.Max(1, _run.PlayerHp - amount);
        }

        private void AddMaxHp(int amount)
        {
            _run.PlayerMaxHp += amount;
            _run.PlayerHp = Math.Min(_run.PlayerMaxHp, _run.PlayerHp + amount);
        }

        private CardDefinition GainRandomCard(bool upgraded)
        {
            var pool = _catalog.GetRewardPoolCards();
            CardDefinition picked = pool[_run.Rng.Range(0, pool.Count)];
            _run.MasterDeck.Add(new CardInstance { InstanceId = _nextMasterCardId++, CardId = picked.Id, Upgraded = upgraded });
            return picked;
        }

        private int UpgradeRandomCards(int count)
        {
            int upgraded = 0;
            for (int i = 0; i < _run.MasterDeck.Count && upgraded < count; i++)
            {
                CardDefinition def = _catalog.GetCard(_run.MasterDeck[i].CardId);
                if (!_run.MasterDeck[i].Upgraded && def != null && def.Category != CardCategory.Curse)
                {
                    _run.MasterDeck[i].Upgraded = true;
                    upgraded++;
                }
            }
            return upgraded;
        }

        private string RemoveOldestBasicCard()
        {
            if (_run.MasterDeck.Count <= 5) return null;
            CardInstance removed = _run.MasterDeck[0];
            _run.MasterDeck.RemoveAt(0);
            return _catalog.GetCard(removed.CardId) != null ? _catalog.GetCard(removed.CardId).DisplayName : removed.CardId;
        }

        public bool ResolveEventChoice(int choiceIndex)
        {
            if (_run.Screen != RunScreen.Event || _run.CurrentEvent == null || _run.CurrentEvent.Resolved) return false;
            ActiveEventState ev = _run.CurrentEvent;
            if (choiceIndex < 0 || choiceIndex >= ev.Choices.Count || !ev.Choices[choiceIndex].Enabled) return false;

            if (ev.EventId == "evt_arcane_altar")
            {
                if (choiceIndex == 0)
                {
                    _run.PlayerHp = Math.Max(1, _run.PlayerHp - 12);
                    string cid = RollUnownedCore();
                    if (!string.IsNullOrEmpty(cid))
                    {
                        GrantCore(cid);
                        ev.OutcomeText = _run.PendingCoreDecision != null
                            ? "鲜血点亮祭坛！核心已满，需选择替换或熔炼「" + _catalog.GetCore(cid).DisplayName + "」。"
                            : "鲜血点亮祭坛！获得了回廊核心「" + _catalog.GetCore(cid).DisplayName + "」。";
                    }
                    else
                    {
                        _run.Coins += 90;
                        ev.OutcomeText = "你已集齐全部核心，祭坛化作 90 晶币落入囊中。";
                    }
                }
                else if (choiceIndex == 1)
                {
                    _run.Coins += 55;
                    ev.OutcomeText = "你收集了 55 枚凝结的回廊晶币。";
                }
                else
                {
                    _run.PlayerHp = Math.Min(_run.PlayerMaxHp, _run.PlayerHp + 8);
                    ev.OutcomeText = "你在廊柱旁稍作喘息，回复了 8 点生命。";
                }
            }
            else if (ev.EventId == "evt_leyline_mirror")
            {
                if (choiceIndex == 0)
                {
                    int upgCount = 0;
                    for (int i = 0; i < _run.MasterDeck.Count && upgCount < 2; i++)
                    {
                        if (!_run.MasterDeck[i].Upgraded && _catalog.GetCard(_run.MasterDeck[i].CardId).Category != CardCategory.Curse)
                        {
                            _run.MasterDeck[i].Upgraded = true;
                            upgCount++;
                        }
                    }
                    ev.OutcomeText = "魔镜闪过银辉，成功淬炼升级了 " + upgCount + " 张卡牌！";
                }
                else if (choiceIndex == 1)
                {
                    _run.PlayerHp = Math.Max(1, _run.PlayerHp - 6);
                    var pool = _catalog.GetRewardPoolCards();
                    CardDefinition picked = pool[_run.Rng.Range(0, pool.Count)];
                    _run.MasterDeck.Add(new CardInstance { InstanceId = _nextMasterCardId++, CardId = picked.Id, Upgraded = true });
                    ev.OutcomeText = "裂缝中跃出一张「" + picked.DisplayName + "+」，代价是 6 点生命。";
                }
                else
                {
                    ev.OutcomeText = "你克制了好奇心，继续向回廊深处迈进。";
                }
            }
            else if (ev.EventId == "evt_ember_peddler")
            {
                if (choiceIndex == 0 && _run.Coins >= 45)
                {
                    _run.Coins -= 45;
                    var pool = _catalog.GetRewardPoolCards();
                    CardDefinition picked = pool[_run.Rng.Range(0, pool.Count)];
                    _run.MasterDeck.Add(new CardInstance { InstanceId = _nextMasterCardId++, CardId = picked.Id, Upgraded = true });
                    ev.OutcomeText = "行商递给你一张泛光的「" + picked.DisplayName + "+」。";
                }
                else if (choiceIndex == 1 && _run.MasterDeck.Count > 5)
                {
                    CardInstance removed = _run.MasterDeck[0];
                    _run.MasterDeck.RemoveAt(0);
                    ev.OutcomeText = "青火吞没了「" + _catalog.GetCard(removed.CardId).DisplayName + "」，牌组更轻盈了。";
                }
                else
                {
                    _run.Coins += 20;
                    ev.OutcomeText = "行商抛来 20 晶币作为路费。";
                }
            }
            else if (ev.EventId == "evt_storm_shrine")
            {
                if (choiceIndex == 0)
                {
                    AddMaxHp(8);
                    ev.OutcomeText = "元素共鸣重塑了你的经脉，最大生命 +8！";
                }
                else
                {
                    _run.NextBattlePresetTerrain = ZoneTerrain.Charged;
                    _run.Coins += 35;
                    ev.OutcomeText = "雷域印记已铭刻，下场战斗前廊起手为「雷域」，并获 35 晶币！";
                }
            }
            else if (ev.EventId == "evt_gem_surveyor")
            {
                if (choiceIndex == 0 && _run.Coins >= 30)
                {
                    _run.Coins -= 30;
                    _run.BonusElementPct += 10;
                    ev.OutcomeText = "残卷上的推演与你记忆中的每一次反应重合：本局元素伤害 +10%。";
                }
                else if (choiceIndex == 1)
                {
                    HealPlayer(12);
                    ev.OutcomeText = "你按残卷的呼吸法调息，回复 12 点生命。";
                }
                else
                {
                    _run.Coins += 24;
                    ev.OutcomeText = "「感知宝石？」收藏家付了 24 晶币，只想要那张纸。";
                }
            }
            else if (ev.EventId == "evt_reaction_primer")
            {
                if (choiceIndex == 0)
                {
                    _run.ReactionBonusPct += 10;
                    ev.OutcomeText = "引信燃起，所有元素反应的伤害永久提升 10%（本局）。";
                }
                else if (choiceIndex == 1)
                {
                    int n = UpgradeRandomCards(1);
                    ev.OutcomeText = n > 0 ? "你取下引信徽章，淬炼了 1 张卡牌。" : "牌组已无可淬炼的卡牌，徽章化为 20 晶币。";
                    if (n == 0) _run.Coins += 20;
                }
                else
                {
                    LoseHp(8);
                    _run.Coins += 45;
                    ev.OutcomeText = "你割破手掌搜集引信粉，付出 8 点生命，换来 45 晶币。";
                }
            }
            else if (ev.EventId == "evt_quiet_spring")
            {
                if (choiceIndex == 0)
                {
                    int heal = Math.Max(1, _run.PlayerMaxHp * 30 / 100);
                    HealPlayer(heal);
                    ev.OutcomeText = "泉水无声地淌过伤口，回复 " + heal + " 点生命。";
                }
                else if (choiceIndex == 1)
                {
                    AddMaxHp(10);
                    ev.OutcomeText = "泉水淬炼了你的血脉，最大生命 +10。";
                }
                else
                {
                    _run.Coins -= 15;
                    HealPlayer(20);
                    ev.OutcomeText = "晶币沉入泉底，20 点生命随着涟漪回到你身上。";
                }
            }
            else if (ev.EventId == "evt_merchant_cart")
            {
                if (choiceIndex == 0 && _run.Coins >= 110)
                {
                    _run.Coins -= 110;
                    string cid = RollUnownedCore();
                    if (!string.IsNullOrEmpty(cid)) GrantCore(cid);
                    ev.OutcomeText = string.IsNullOrEmpty(cid) ? "商人摊手：核心都卖光了，退你 110 晶币。" : "你买下了封存的核心「" + _catalog.GetCore(cid).DisplayName + "」。";
                    if (string.IsNullOrEmpty(cid)) _run.Coins += 110;
                }
                else if (choiceIndex == 1 && _run.Coins >= 55)
                {
                    _run.Coins -= 55;
                    CardDefinition c = GainRandomCard(true);
                    ev.OutcomeText = "强化卷轴化作「" + c.DisplayName + "+」落入牌组。";
                }
                else
                {
                    string removed = RemoveOldestBasicCard();
                    _run.Coins += 30;
                    ev.OutcomeText = string.IsNullOrEmpty(removed)
                        ? "牌组太薄，商人只肯给 30 晶币路费。"
                        : "你卖出「" + removed + "」，获得 30 晶币。";
                }
            }
            else if (ev.EventId == "evt_duplicate_echo")
            {
                if (choiceIndex == 0)
                {
                    string cid = RollUnownedCore();
                    if (!string.IsNullOrEmpty(cid)) GrantCore(cid);
                    ev.OutcomeText = string.IsNullOrEmpty(cid)
                        ? "石碑只回荡出空响，化作 30 晶币。"
                        : (_run.PendingCoreDecision != null
                            ? "回声凝成核心，但你的槽位已满，需要抉择。"
                            : "回声凝成了「" + _catalog.GetCore(cid).DisplayName + "」。");
                    if (string.IsNullOrEmpty(cid)) _run.Coins += 30;
                }
                else if (choiceIndex == 1)
                {
                    CardDefinition c = GainRandomCard(false);
                    ev.OutcomeText = "你记下了那道尾音，获得卡牌「" + c.DisplayName + "」。";
                }
                else
                {
                    _run.Coins += 20;
                    ev.OutcomeText = "石碑把一句玩笑念了二十遍，路人付了 20 晶币让你闭嘴。";
                }
            }
            else if (ev.EventId == "evt_forgotten_forge")
            {
                if (choiceIndex == 0)
                {
                    LoseHp(10);
                    int n = UpgradeRandomCards(2);
                    ev.OutcomeText = "炉火复燃，你付出 10 点生命，淬炼了 " + n + " 张卡牌。";
                }
                else if (choiceIndex == 1)
                {
                    string removed = RemoveOldestBasicCard();
                    AddMaxHp(6);
                    ev.OutcomeText = string.IsNullOrEmpty(removed)
                        ? "炉膛吞不下最后一张牌，只留下 6 点最大生命。"
                        : "「" + removed + "」被熔成铁水，最大生命 +6。";
                }
                else
                {
                    HealPlayer(18);
                    ev.OutcomeText = "你靠在余温未散的炉边，回复 18 点生命。";
                }
            }
            else if (ev.EventId == "evt_leyline_merchant")
            {
                if (choiceIndex == 0 && _run.Coins >= 20)
                {
                    _run.Coins -= 20;
                    _run.NextBattlePresetTerrain = ZoneTerrain.Charged;
                    ev.OutcomeText = "虹色管道接入法杖，下场战斗前廊起手为「雷域」。";
                }
                else if (choiceIndex == 1)
                {
                    LoseHp(4);
                    _run.Coins += 45;
                    ev.OutcomeText = "你抽出一段地脉交给商贩，付出 4 点生命，获得 45 晶币。";
                }
                else
                {
                    HealPlayer(12);
                    ev.OutcomeText = "你婉拒交易，在摊位后睡了一会，回复 12 点生命。";
                }
            }
            else if (ev.EventId == "evt_starlit_crossroads")
            {
                if (choiceIndex == 0)
                {
                    AddMaxHp(12);
                    ev.OutcomeText = "最亮的星落入胸口，最大生命 +12。";
                }
                else if (choiceIndex == 1)
                {
                    _run.Coins += 30;
                    _run.BonusElementPct += 5;
                    ev.OutcomeText = "星屑灌入法杖：获得 30 晶币，本局元素伤害 +5%。";
                }
                else
                {
                    int heal = Math.Max(1, _run.PlayerMaxHp * 20 / 100);
                    HealPlayer(heal);
                    ev.OutcomeText = "你在星图下扎营，回复 " + heal + " 点生命。";
                }
            }
            else if (ev.EventId == "evt_prism_well")
            {
                if (choiceIndex == 0)
                {
                    _run.ReactionBonusPct += 10;
                    ev.OutcomeText = "七色光浸入指节，元素反应伤害 +10%。";
                }
                else if (choiceIndex == 1)
                {
                    _run.BonusElementPct += 8;
                    ev.OutcomeText = "视线被棱镜折射，本局元素伤害 +8%。";
                }
                else
                {
                    CardDefinition c = GainRandomCard(false);
                    ev.OutcomeText = "你捞起一枚棱镜碎片，它展开成卡牌「" + c.DisplayName + "」。";
                }
            }
            else if (ev.EventId == "evt_weary_smith")
            {
                if (choiceIndex == 0)
                {
                    HealPlayer(15);
                    int n = UpgradeRandomCards(1);
                    ev.OutcomeText = "老铁匠睡了一刻，醒来后帮你淬炼了 " + n + " 张牌，你也回复 15 生命。";
                }
                else if (choiceIndex == 1 && _run.Coins >= 35)
                {
                    _run.Coins -= 35;
                    int n = UpgradeRandomCards(2);
                    ev.OutcomeText = "全力一击落下，淬炼了 " + n + " 张卡牌。";
                }
                else
                {
                    _run.Coins += 12;
                    ev.OutcomeText = "他请你喝了一杯烈酒，临别塞给你 12 晶币。";
                }
            }

            ev.Resolved = true;
            UnlockAchievement("ach_event");
            return true;
        }

        public bool LeaveEvent()
        {
            if (_run.Screen != RunScreen.Event || _run.CurrentEvent == null || !_run.CurrentEvent.Resolved) return false;
            _run.CurrentEvent = null;
            AdvanceAfterNode();
            return true;
        }

        public void ReturnToMenu()
        {
            _run.Screen = RunScreen.MainMenu;
        }

        private void AdvanceAfterNode()
        {
            if (_run.StepIndex >= 4)
            {
                // Cleared Act Boss -> advance to next Act with full HP!
                _run.ActIndex++;
                _run.StepIndex = 0;
                _run.PlayerHp = _run.PlayerMaxHp;
                _run.LastNotice = "踏入第 " + (_run.ActIndex + 1) + " 幕 · " +
                    ACT_NAMES[Math.Min(_run.ActIndex, ACT_NAMES.Length - 1)] + "（生命已全额回复）";
            }
            else
            {
                _run.StepIndex++;
            }
            _run.Screen = RunScreen.CorridorMap;
            GenerateDoorsForCurrentStep();
        }

        private EncounterDefinition FindEncounter(string id)
        {
            for (int act = 0; act < ACT_NAMES.Length; act++)
            {
                var list = _catalog.GetEncountersForAct(act);
                for (int i = 0; i < list.Count; i++)
                    if (list[i].Id == id) return list[i];
            }
            return _catalog.GetEncountersForAct(0)[0];
        }

        private void UnlockAchievement(string id)
        {
            if (string.IsNullOrEmpty(id) || AchievementCatalog.Get(id) == null) return;
            if (_meta.AchievementIds == null) _meta.AchievementIds = new List<string>();
            if (_meta.AchievementIds.Contains(id)) return;
            _meta.AchievementIds.Add(id);
            _meta.PendingAchievementId = id;
        }

        public bool AcknowledgeAchievement()
        {
            _meta.PendingAchievementId = null;
            return true;
        }

        // v2.4: maximum equipped relic cores. Overflow offers a replace/melt decision.
        private const int MaxOwnedCores = 6;

        private void GrantCore(string coreId)
        {
            if (string.IsNullOrEmpty(coreId)) return;
            if (_run.OwnedCoreIds.Contains(coreId)) return;
            if (_run.OwnedCoreIds.Count < MaxOwnedCores)
            {
                _run.OwnedCoreIds.Add(coreId);
                UnlockAchievement("ach_first_core");
                if (_run.OwnedCoreIds.Count >= MaxOwnedCores) UnlockAchievement("ach_six_cores");
                return;
            }
            _run.PendingCoreDecision = new CoreDecisionState { OfferedCoreId = coreId };
        }

        public bool DecidePendingCore(int replaceIndex, bool melt)
        {
            CoreDecisionState decision = _run.PendingCoreDecision;
            if (decision == null || string.IsNullOrEmpty(decision.OfferedCoreId)) return false;
            if (!melt && (replaceIndex < 0 || replaceIndex >= _run.OwnedCoreIds.Count)) return false;

            if (melt)
            {
                // Offered core is discarded; the resin still sharpens reactions.
            }
            else
            {
                _run.OwnedCoreIds[replaceIndex] = decision.OfferedCoreId;
            }
            _run.ReactionBonusPct += decision.ReactionBonusPerAction;
            UnlockAchievement("ach_melt");
            _run.PendingCoreDecision = null;
            return true;
        }

        private string RollUnownedCore(List<ShopCoreOffer> excludeOffers = null)
        {
            var all = _catalog.GetAllCores();
            var avail = new List<string>();
            for (int i = 0; i < all.Count; i++)
            {
                string id = all[i].Id;
                if (_run.OwnedCoreIds.Contains(id)) continue;
                if (decisionPendingFor(id)) continue;
                bool dup = false;
                if (excludeOffers != null)
                {
                    for (int j = 0; j < excludeOffers.Count; j++)
                        if (excludeOffers[j].CoreId == id) dup = true;
                }
                if (!dup) avail.Add(id);
            }
            if (avail.Count == 0) return null;
            return avail[_run.Rng.Range(0, avail.Count)];
        }

        private bool decisionPendingFor(string coreId)
        {
            return _run.PendingCoreDecision != null && _run.PendingCoreDecision.OfferedCoreId == coreId;
        }
    }
}
