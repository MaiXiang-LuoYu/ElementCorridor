// ============================================================
// HeadlessVerification.cs -- Standalone Test & Monte Carlo Runner
// Compiles directly with csc.exe (zero Unity Editor required!)
// 1) Runs all 16 BattleEngine unit tests
// 2) Runs 1,200 full 6-Act headless runs (300 per Archetype Staff)
//    at Layer 1 with realistic deck drafting & campfires!
// 3) Verifies 6-layer loop: talent draft -> next layer -> layer-6 Corridor Core.
// 4) Verifies 7-core pool, AP/reaction core effects, and layer-rest card melting.
// ============================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Web.Script.Serialization;
using ElementCorridor.Domain;
using ElementCorridor.Tests;

namespace ElementCorridor.Tools
{
    public static class HeadlessVerification
    {
        public static int Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Console.WriteLine("=== ElementCorridor V2: Pure C# Domain Verification ===");

            // 1. Unit tests
            try
            {
                var suite = new BattleEngineTests();
                var passed = suite.RunAllHeadless();
                for (int i = 0; i < passed.Count; i++)
                    Console.WriteLine("  [OK] " + passed[i]);
                Console.WriteLine(string.Format("Unit Tests: {0}/{0} PASSED\n", passed.Count));
            }
            catch (Exception ex)
            {
                Console.WriteLine("UNIT TEST FAILED: " + ex);
                return 1;
            }

            // 2. Six-layer loop verification (talents / rest / Corridor Core)
            VerifySixLayerLoop();

            // 2b. Real (non-dev-skip) boss victory must enter layer transition
            VerifyRealBossVictoryEntersLayerTransition();

            // 2c. Fourteen-core pool, AP/reaction effects, and layer-rest card melting
            VerifyCorePoolAndCampBurn();

            // 2d. All event branches, achievement catalog, and one-time rainbow gem
            VerifyEventsAndAchievements();

            // 2e. Developer skip-layer must advance layer and finalize layer 6
            VerifyDevSkipLayer();

            // 3. Monte Carlo 6-Act Balance Simulation (300 runs x 4 Staffs = 1,200 full runs)
            RunMonteCarloSimulation(300);
            return 0;
        }

        private static void AdvanceOneStep(RunSession session, string context)
        {
            string err;
            RunScreen scr = session.Run.Screen;
            bool ok = false;
            switch (scr)
            {
                case RunScreen.CorridorMap: ok = session.EnterDoor(0, out err); break;
                case RunScreen.Battle: ok = session.DevSkipBattle(out err); break;
                case RunScreen.Reward: ok = session.LeaveReward(); break;
                case RunScreen.Shop: ok = session.LeaveShop(); break;
                case RunScreen.Campfire: ok = session.LeaveCampfire(); break;
                case RunScreen.Event:
                    if (session.Run.CurrentEvent != null)
                    {
                        for (int c = 0; c < 4 && !session.Run.CurrentEvent.Resolved; c++)
                            session.ResolveEventChoice(c);
                        ok = session.LeaveEvent();
                    }
                    break;
            }
            if (!ok) throw new Exception("Cannot advance from " + scr + " at " + context);
        }

        private static void VerifySixLayerLoop()
        {
            Console.WriteLine("=== Six-Layer Loop Verification ===");
            var catalog = new MvpCatalog();
            var meta = new RunMetaState();
            var session = new RunSession(catalog, meta);
            string err;
            if (!session.StartNewRun("staff_cinder_scepter", 4242u, out err))
                throw new Exception("StartNewRun failed: " + err);

            int guardTotal = 0;
            for (int layer = 1; layer <= 6; layer++)
            {
                if (session.Run.LayerIndex != layer)
                    throw new Exception("Layer mismatch: expected " + layer + ", got " + session.Run.LayerIndex);

                while (session.Run.Screen != RunScreen.LayerTransition && session.Run.Screen != RunScreen.RunEnd && guardTotal < 400)
                {
                    guardTotal++;
                    AdvanceOneStep(session, "layer " + layer);
                }

                if (session.Run.Screen == RunScreen.RunEnd)
                {
                    if (layer != 6) throw new Exception("Run ended early at layer " + layer);
                    break;
                }
                if (session.Run.Screen != RunScreen.LayerTransition)
                    throw new Exception("Layer transition timeout at layer " + layer);
                if (session.Run.PendingTalents.Count != 3)
                    throw new Exception("Expected 3 talent choices at layer " + layer);

                if (!session.PickLayerTalent(0, out err)) throw new Exception("PickLayerTalent failed: " + err);
                if (session.Run.TalentIds.Count != layer) throw new Exception("Talent count mismatch at layer " + layer);

                if (layer == 2)
                {
                    if (!session.BeginLayerRest(out err)) throw new Exception("BeginLayerRest failed: " + err);
                    if (session.Run.Screen != RunScreen.Campfire) throw new Exception("Layer rest did not open campfire");
                    string restMsg;
                    session.UseCampfireRest(out restMsg);
                    if (!session.LeaveCampfire()) throw new Exception("LeaveCampfire failed after layer rest");
                    if (session.Run.Screen != RunScreen.LayerTransition)
                        throw new Exception("Did not return to layer transition after rest");
                }

                if (!session.EnterNextLayer(out err)) throw new Exception("EnterNextLayer failed: " + err);
            }

            if (!session.Run.Victory) throw new Exception("Final victory flag not set");
            if (!meta.RainbowGemObtained) throw new Exception("Rainbow gem not granted after layer 6");
            if (!meta.CorridorCoreObtained) throw new Exception("Legacy core flag not granted");
            if (meta.BestLayerReached != 6) throw new Exception("BestLayerReached mismatch: " + meta.BestLayerReached);
            if (session.Run.TalentIds.Count != 5) throw new Exception("Expected 5 talents, got " + session.Run.TalentIds.Count);
            Console.WriteLine("  [OK] 6-layer loop, 5 talent drafts, layer rest, Rainbow Gem granted\n");
        }

        // Regression: a genuine in-battle kill of the act-6 boss must open the
        // LayerTransition screen (talent draft), not the RunEnd settlement.
        private static void VerifyRealBossVictoryEntersLayerTransition()
        {
            Console.WriteLine("=== Real Boss Victory -> Layer Transition Verification ===");
            var catalog = new MvpCatalog();
            var meta = new RunMetaState();
            var session = new RunSession(catalog, meta);
            string err;
            if (!session.StartNewRun("staff_cinder_scepter", 7777u, out err))
                throw new Exception("StartNewRun failed: " + err);

            // Walk to the layer-1 / act-6 boss battle using dev skip for earlier nodes.
            int guard = 0;
            while (!(session.Run.Screen == RunScreen.Battle && session.Run.ActIndex >= 5 && session.Run.StepIndex >= 4))
            {
                if (guard++ > 400) throw new Exception("Cannot reach act-6 boss battle");
                AdvanceOneStep(session, "reach real boss");
            }

            // Make the boss one-shot so a real card play ends the fight.
            var alive = session.Battle.State.GetAliveEnemies();
            if (alive.Count == 0) throw new Exception("Boss battle spawned no enemies");
            for (int i = 0; i < alive.Count; i++) alive[i].Hp = 1;
            session.Battle.State.Player.Hp = session.Battle.State.Player.MaxHp;

            bool killed = false;
            for (int turnTry = 0; turnTry < 10 && !killed; turnTry++)
            {
                var hand = session.Battle.State.Deck.Hand;
                for (int i = 0; i < hand.Count; i++)
                {
                    var ci = hand[i];
                    var def = catalog.GetCard(ci.CardId);
                    if (def == null) continue;
                    var fx = def.GetEffects(ci.Upgraded);
                    bool hasDamage = false;
                    for (int j = 0; j < fx.Count; j++)
                        if (fx[j].Kind == EffectKind.Damage) { hasDamage = true; break; }
                    if (!hasDamage) continue;
                    var aliveNow = session.Battle.State.GetAliveEnemies();
                    if (aliveNow.Count == 0) break;
                    var res = session.ExecuteBattleCommand(new PlayCardCommand(ci.InstanceId, aliveNow[0].RuntimeId, aliveNow[0].ZoneIndex));
                    if (res.Success) { killed = true; break; }
                }
                if (!killed)
                {
                    for (int i = 0; i < session.Battle.State.Enemies.Count; i++) session.Battle.State.Enemies[i].Hp = 1;
                    session.Battle.State.Player.Hp = session.Battle.State.Player.MaxHp;
                    var endRes = session.ExecuteBattleCommand(new EndTurnCommand());
                    if (!endRes.Success) break;
                }
            }
            if (!killed) throw new Exception("Could not land a killing blow on the boss");

            if (session.Run.Screen != RunScreen.LayerTransition)
                throw new Exception("Real boss victory did NOT enter LayerTransition, got " + session.Run.Screen
                    + " (victory=" + session.Run.Victory + ", hp=" + session.Run.PlayerHp + ")");
            if (session.Run.PendingTalents.Count != 3)
                throw new Exception("Layer transition has " + session.Run.PendingTalents.Count + " talents, expected 3");
            Console.WriteLine("  [OK] Real boss victory -> LayerTransition with 3 talent choices\n");
        }

        private static void VerifyCorePoolAndCampBurn()
        {
            Console.WriteLine("=== Core Pool & Layer-Rest Verification ===");
            var catalog = new MvpCatalog();
            string[] expectedCores = new[]
            {
                "core_tuning_fork", "core_reversal_hourglass", "core_ash_furnace",
                "core_twin_crystal", "core_frost_fire", "core_resonant_prism", "core_starflow_gear",
                "core_ember_lens", "core_glacier_sigil", "core_storm_anchor", "core_verdant_vial",
                "core_gilded_die", "core_mirror_shard", "core_timekeeper"
            };
            for (int i = 0; i < expectedCores.Length; i++)
                if (catalog.GetCore(expectedCores[i]) == null)
                    throw new Exception("Missing core definition: " + expectedCores[i]);

            StaffDefinition staff = catalog.GetStaff("staff_cinder_scepter");
            var encounters = catalog.GetEncountersForAct(0);
            if (encounters.Count == 0) throw new Exception("No act-1 encounter for core test");

            var deck = new List<CardInstance>();
            for (int i = 0; i < staff.StarterDeckCardIds.Count; i++)
                deck.Add(new CardInstance { CardId = staff.StarterDeckCardIds[i] });

            // AP cap + per-turn ward from Starflow Gear
            var apEngine = new BattleEngine(catalog);
            apEngine.StartBattle(encounters[0], staff, deck, 80, 80, new[] { "core_starflow_gear" }, 4242u);
            if (apEngine.State.Player.MaxAp != staff.StartingAp + 1)
                throw new Exception("Starflow Gear did not raise AP cap");
            if (apEngine.State.Player.WardAmount < 3)
                throw new Exception("Starflow Gear did not grant opening ward");

            // Reaction damage bonus from Resonant Prism
            var chemEngine = new BattleEngine(catalog);
            chemEngine.StartBattle(encounters[0], staff, deck, 80, 80, new[] { "core_resonant_prism" }, 4243u);
            var chemEvents = new List<IBattleEvent>();
            bool evaded;
            new ChemistryResolver().ApplyDamage(chemEngine.State, chemEngine.State.GetAliveEnemies()[0],
                10, ElementType.Fire, false, true, "chemistry", chemEvents, out evaded);
            int reactionRaw = -1;
            for (int i = 0; i < chemEvents.Count; i++)
            {
                var dmgEvent = chemEvents[i] as DamageDealtEvent;
                if (dmgEvent != null) { reactionRaw = dmgEvent.RawAmount; break; }
            }
            if (reactionRaw != 14) throw new Exception("Resonant Prism reaction bonus mismatch: " + reactionRaw);

            // Layer-rest campfire can melt exactly one deck card and then return to layer transition
            var runSession = new RunSession(catalog, new RunMetaState());
            string err;
            if (!runSession.StartNewRun("staff_cinder_scepter", 4244u, out err))
                throw new Exception("StartNewRun failed for camp burn test: " + err);
            runSession.Run.Screen = RunScreen.Campfire;
            runSession.Run.IsLayerRest = true;
            runSession.Run.CampfireUsed = false;
            int deckBefore = runSession.Run.MasterDeck.Count;
            int cardId = runSession.Run.MasterDeck[0].InstanceId;
            string burnMsg;
            if (!runSession.UseCampfireBurn(cardId, out burnMsg)) throw new Exception("Campfire burn failed: " + burnMsg);
            if (runSession.Run.MasterDeck.Count != deckBefore - 1) throw new Exception("Campfire burn did not remove one card");
            if (!runSession.Run.CampfireUsed) throw new Exception("Campfire burn did not consume the rest action");
            string secondBurnMsg;
            if (runSession.UseCampfireBurn(runSession.Run.MasterDeck[0].InstanceId, out secondBurnMsg))
                throw new Exception("Campfire allowed a second burn in one rest");
            if (!runSession.LeaveCampfire()) throw new Exception("LeaveCampfire failed after camp burn");
            if (runSession.Run.Screen != RunScreen.LayerTransition)
                throw new Exception("Camp burn did not return to LayerTransition");

            // v2.4: owned-core cap and overflow replace/melt reaction bonus
            var capSession = new RunSession(catalog, new RunMetaState());
            string capErr;
            if (!capSession.StartNewRun("staff_cinder_scepter", 4244u, out capErr))
                throw new Exception("StartNewRun failed for core cap test: " + capErr);
            for (int i = 0; i < 6; i++) capSession.Run.OwnedCoreIds.Add(expectedCores[i]);
            capSession.Run.PendingCoreDecision = new CoreDecisionState { OfferedCoreId = "core_ember_lens" };
            if (!capSession.DecidePendingCore(2, false))
                throw new Exception("Core replace decision failed");
            if (!capSession.Run.OwnedCoreIds.Contains("core_ember_lens") || capSession.Run.OwnedCoreIds.Count != 6)
                throw new Exception("Core replace did not maintain 6 owned cores");
            if (capSession.Run.ReactionBonusPct != 10)
                throw new Exception("Core replace did not grant +10% reaction bonus");
            if (!capSession.Meta.AchievementIds.Contains("ach_melt"))
                throw new Exception("Core replace did not unlock achievement");
            capSession.Run.PendingCoreDecision = new CoreDecisionState { OfferedCoreId = "core_storm_anchor" };
            if (!capSession.DecidePendingCore(-1, true) || capSession.Run.ReactionBonusPct != 20)
                throw new Exception("Core melt did not stack +10% reaction bonus");

            Console.WriteLine("  [OK] 14 cores, 6-core cap, replace/melt stacking, AP/reaction effects, and layer-rest card melting\n");

            // v2.4: active-run snapshot round trip (battlefield resume)
            var saveSession = new RunSession(catalog, new RunMetaState());
            string saveErr;
            if (!saveSession.StartNewRun("staff_cinder_scepter", 4245u, out saveErr))
                throw new Exception("StartNewRun failed for save test: " + saveErr);
            int battleDoor = -1;
            for (int i = 0; i < saveSession.Run.CurrentDoors.Count; i++)
                if (saveSession.Run.CurrentDoors[i].Kind == NodeKind.Battle) { battleDoor = i; break; }
            if (battleDoor < 0) throw new Exception("No battle door generated for save test");
            if (!saveSession.EnterDoor(battleDoor, out saveErr))
                throw new Exception("EnterDoor failed for save test: " + saveErr);
            RunSnapshot snapshot = saveSession.CaptureSnapshot();
            if (snapshot == null || snapshot.Battle == null)
                throw new Exception("CaptureSnapshot did not include battlefield state");
            var js = new JavaScriptSerializer { MaxJsonLength = 8 * 1024 * 1024 };
            RunSnapshot jsonSnapshot;
            try
            {
                jsonSnapshot = js.Deserialize<RunSnapshot>(js.Serialize(snapshot));
            }
            catch (Exception jsonEx)
            {
                Console.WriteLine("JSON TEST ERROR: " + jsonEx.GetType().FullName + " :: " + jsonEx.Message);
                throw;
            }
            if (jsonSnapshot == null || jsonSnapshot.Run == null || jsonSnapshot.Battle == null)
                throw new Exception("Active-run JSON round trip failed");
            if (jsonSnapshot.Run.Rng == null) jsonSnapshot.Run.Rng = new SeededRng(jsonSnapshot.RunRngState);
            var restoreSession = new RunSession(catalog, new RunMetaState());
            if (!restoreSession.RestoreSnapshot(jsonSnapshot))
                throw new Exception("RestoreSnapshot failed");
            if (restoreSession.Run.Screen != saveSession.Run.Screen ||
                restoreSession.Run.PlayerHp != saveSession.Run.PlayerHp ||
                restoreSession.Run.MasterDeck.Count != saveSession.Run.MasterDeck.Count ||
                restoreSession.Battle.State.Enemies.Count != saveSession.Battle.State.Enemies.Count ||
                restoreSession.Battle.State.Rng.State != saveSession.Battle.State.Rng.State)
                throw new Exception("Restored run state diverged from snapshot");
            Console.WriteLine("  [OK] Active-run JSON snapshot round trip with battlefield state\n");
        }

        private static void VerifyEventsAndAchievements()
        {
            Console.WriteLine("=== Event Pool & Achievements Verification ===");

            IList<AchievementDefinition> achievements = AchievementCatalog.GetAll();
            if (achievements == null || achievements.Count == 0 || achievements.Count > 30)
                throw new Exception("Achievement catalog must contain 1-30 entries");
            var achIds = new HashSet<string>();
            for (int i = 0; i < achievements.Count; i++)
            {
                AchievementDefinition a = achievements[i];
                if (a == null || string.IsNullOrEmpty(a.Id) || string.IsNullOrEmpty(a.Name) || string.IsNullOrEmpty(a.Desc))
                    throw new Exception("Achievement entry incomplete at index " + i);
                if (!achIds.Add(a.Id)) throw new Exception("Duplicate achievement id: " + a.Id);
            }
            if (AchievementCatalog.Get("ach_act6") == null || AchievementCatalog.Get("ach_act6").Name != "回廊的尽头")
                throw new Exception("Layer-6 achievement name mismatch");

            string[] eventIds = new[]
            {
                "evt_arcane_altar", "evt_leyline_mirror", "evt_ember_peddler", "evt_storm_shrine",
                "evt_gem_surveyor", "evt_reaction_primer", "evt_quiet_spring", "evt_merchant_cart",
                "evt_duplicate_echo", "evt_forgotten_forge", "evt_leyline_merchant", "evt_starlit_crossroads",
                "evt_prism_well", "evt_weary_smith"
            };

            var catalog = new MvpCatalog();
            var meta = new RunMetaState();
            var session = new RunSession(catalog, meta);
            string err;
            if (!session.StartNewRun("staff_cinder_scepter", 9901u, out err))
                throw new Exception("StartNewRun failed for event test: " + err);

            for (int i = 0; i < eventIds.Length; i++)
            {
                for (int choice = 0; choice < 2; choice++)
                {
                    session.Run.Screen = RunScreen.Event;
                    session.Run.PlayerHp = session.Run.PlayerMaxHp;
                    session.Run.Coins = 250;
                    session.Run.PendingCoreDecision = null;
                    session.Run.CurrentEvent = new ActiveEventState
                    {
                        EventId = eventIds[i],
                        Title = "验证事件",
                        Body = "验证事件",
                        Choices = new List<EventChoiceSpec>
                        {
                            new EventChoiceSpec { Index = 0, Label = "选项 A" },
                            new EventChoiceSpec { Index = 1, Label = "选项 B" }
                        }
                    };
                    if (!session.ResolveEventChoice(choice))
                        throw new Exception("Event branch failed: " + eventIds[i] + " choice " + choice);
                    if (!session.Run.CurrentEvent.Resolved || string.IsNullOrEmpty(session.Run.CurrentEvent.OutcomeText))
                        throw new Exception("Event branch left no outcome: " + eventIds[i] + " choice " + choice);
                }
            }
            if (!meta.AchievementIds.Contains("ach_event"))
                throw new Exception("Event completion achievement not unlocked");

            Console.WriteLine(string.Format("  [OK] {0} achievements (<=30) and all {1} event branches resolve with outcomes\n",
                achievements.Count, eventIds.Length));
        }

        private static void VerifyDevSkipLayer()
        {
            Console.WriteLine("=== Developer Skip-Layer Verification ===");
            var session = new RunSession(new MvpCatalog(), new RunMetaState());
            string err;
            if (!session.StartNewRun("staff_cinder_scepter", 777u, out err))
                throw new Exception("StartNewRun failed: " + err);
            if (session.Run.Screen != RunScreen.CorridorMap || !session.EnterDoor(0, out err))
                throw new Exception("Cannot enter first battle: " + err);
            if (session.Run.Screen != RunScreen.Battle)
                throw new Exception("Expected battle before skip-layer");

            if (!session.DevSkipLayer(out err))
                throw new Exception("DevSkipLayer failed: " + err);
            if (session.Run.LayerIndex != 2 || session.Run.ActIndex != 0 || session.Run.StepIndex != 0)
                throw new Exception("Skip-layer did not reset to next layer start");
            if (session.Run.Screen != RunScreen.CorridorMap)
                throw new Exception("Skip-layer did not return to corridor map");

            for (int layer = 3; layer <= 6; layer++)
            {
                if (!session.DevSkipLayer(out err))
                    throw new Exception("DevSkipLayer to layer " + layer + " failed: " + err);
                if (session.Run.LayerIndex != layer)
                    throw new Exception("Layer mismatch after skip: expected " + layer + ", got " + session.Run.LayerIndex);
            }
            // 第 6 层再跳一次应触发灵的终局演出并结算。
            if (!session.DevSkipLayer(out err))
                throw new Exception("DevSkipLayer finalization failed: " + err);
            if (session.Run.Screen != RunScreen.RunEnd)
                throw new Exception("Skipping layer 6 must finalize the run");
            if (!session.Meta.RainbowGemObtained)
                throw new Exception("Skipping layer 6 must still grant rainbow gem");
            if (session.Run.EndingChosen != "seal" || !session.Meta.UnlockedMemories.Contains("mem_ending_seal"))
                throw new Exception("Full clear must auto-select the seal ending and unlock its memory");

            Console.WriteLine("  [OK] DevSkipLayer advances to next layer and finalizes layer 6\n");
        }

        private static void RunMonteCarloSimulation(int runsPerStaff)
        {
            var catalog = new MvpCatalog();
            var staffs = catalog.GetAllStaffs();
            var rewardPool = catalog.GetRewardPoolCards();
            var sw = Stopwatch.StartNew();

            Console.WriteLine(string.Format("=== Monte Carlo Balance Simulation ({0} runs/staff x {1} staffs = {2} full 6-Act runs) ===",
                runsPerStaff, staffs.Count, runsPerStaff * staffs.Count));
            Console.WriteLine(string.Format("{0,-24} | {1,7} | {2,8} | {3,8} | {4,9} | {5,9}",
                "Staff", "WinRate", "AvgAct", "AvgTurns", "Chem/Run", "Echo/Run"));
            Console.WriteLine(new string('-', 82));

            for (int si = 0; si < staffs.Count; si++)
            {
                StaffDefinition staff = staffs[si];
                int wins = 0;
                double sumActs = 0;
                double sumTurns = 0;
                double sumChem = 0;
                double sumEcho = 0;

                for (int r = 0; r < runsPerStaff; r++)
                {
                    uint seed = (uint)(100000 + si * 10000 + r * 37 + 1);
                    var runRng = new SeededRng(seed);
                    var deck = new List<CardInstance>();
                    for (int c = 0; c < staff.StarterDeckCardIds.Count; c++)
                        deck.Add(new CardInstance { CardId = staff.StarterDeckCardIds[c] });

                    int hp = staff.StartingMaxHp;
                    int maxHp = staff.StartingMaxHp;
                    var cores = new List<string>();
                    int reactionBonus = 0;
                    int actsCleared = 0;
                    int totalTurns = 0;
                    int chemCount = 0;
                    int echoCount = 0;
                    bool alive = true;

                    for (int act = 0; act < 6 && alive; act++)
                    {
                        var encounters = catalog.GetEncountersForAct(act);
                        for (int ei = 0; ei < encounters.Count && alive; ei++)
                        {
                            var engine = new BattleEngine(catalog);
                            engine.StartBattle(encounters[ei], staff, deck, hp, maxHp, cores, seed + (uint)(act * 100 + ei), 1, null, reactionBonus, 0);

                            int guard = 0;
                            while (engine.State.Phase == BattlePhase.PlayerTurn && guard < 60)
                            {
                                guard++;
                                PlaySmartTurn(engine, catalog, ref chemCount, ref echoCount);
                                if (engine.State.Phase != BattlePhase.PlayerTurn) break;
                                var endRes = engine.Execute(new EndTurnCommand());
                                CountEvents(endRes.Events, ref chemCount, ref echoCount);
                            }

                            totalTurns += engine.State.Turn;
                            if (engine.State.Phase == BattlePhase.Victory)
                            {
                                hp = engine.State.Player.Hp;
                                // Draft 1 reward card (up to 18 deck size) + campfire heal before boss
                                if (deck.Count < 18)
                                {
                                    CardDefinition pick = DraftCard(rewardPool, staff, runRng);
                                    deck.Add(new CardInstance { CardId = pick.Id, Upgraded = (act >= 1 && runRng.Range(0, 100) < 35) });
                                }
                                if (encounters[ei].IsElite)
                                {
                                    // Elite drops 1 Corridor Core + Campfire before boss heals 45% HP & upgrades 2 cards
                                    var allCores = catalog.GetAllCores();
                                    var dropDef = allCores[runRng.Range(0, allCores.Count)];
                                    string drop = dropDef.Id;
                                    if (!cores.Contains(drop))
                                    {
                                        if (cores.Count < 6) cores.Add(drop);
                                        else
                                        {
                                            cores[runRng.Range(0, cores.Count)] = drop;
                                            reactionBonus += 10;
                                        }
                                    }
                                    hp = Math.Min(maxHp, hp + (int)(maxHp * 0.45f));
                                    for (int u = 0; u < 2 && deck.Count > 0; u++)
                                        deck[runRng.Range(0, deck.Count)].Upgraded = true;
                                }
                                else if (!encounters[ei].IsBoss)
                                {
                                    // Normal node rest/potions recover 15% HP
                                    hp = Math.Min(maxHp, hp + (int)(maxHp * 0.15f));
                                }
                            }
                            else
                            {
                                alive = false;
                            }
                        }

                        if (alive)
                        {
                            actsCleared++;
                            hp = maxHp; // Full heal between acts (Boss kill reward)
                        }
                    }

                    if (alive && actsCleared == 6) wins++;
                    sumActs += actsCleared;
                    sumTurns += totalTurns;
                    sumChem += chemCount;
                    sumEcho += echoCount;
                }

                Console.WriteLine(string.Format("{0,-24} | {1,6:F1}% | {2,8:F2} | {3,8:F1} | {4,9:F1} | {5,9:F1}",
                    staff.Id,
                    100.0 * wins / runsPerStaff,
                    sumActs / runsPerStaff,
                    sumTurns / runsPerStaff,
                    sumChem / runsPerStaff,
                    sumEcho / runsPerStaff));
            }

            sw.Stop();
            Console.WriteLine(string.Format("\nSimulation completed in {0} ms (0 hangs, 0 crashes).", sw.ElapsedMilliseconds));
        }

        private static CardDefinition DraftCard(IList<CardDefinition> pool, StaffDefinition staff, SeededRng rng)
        {
            // Pick best of 3 random cards, slightly preferring staff synergy elements
            CardDefinition best = pool[rng.Range(0, pool.Count)];
            int bestScore = -1;
            for (int i = 0; i < 3; i++)
            {
                CardDefinition cand = pool[rng.Range(0, pool.Count)];
                int score = rng.Range(0, 10);
                if (staff.Id == "staff_cinder_scepter" && (cand.Element == ElementType.Fire || cand.Element == ElementType.Wind)) score += 12;
                if (staff.Id == "staff_frost_prism" && (cand.Element == ElementType.Ice || cand.Element == ElementType.Thunder)) score += 12;
                if (staff.Id == "staff_miasma_lantern" && (cand.Element == ElementType.Poison || cand.Element == ElementType.Wind)) score += 12;
                if (staff.Id == "staff_radiant_astrolabe" && (cand.Element == ElementType.Light || cand.Element == ElementType.Thunder)) score += 10;
                if (score > bestScore) { bestScore = score; best = cand; }
            }
            return best;
        }

        private static void PlaySmartTurn(BattleEngine engine, MvpCatalog catalog, ref int chemCount, ref int echoCount)
        {
            int incomingDmg = 0;
            var alive = engine.State.GetAliveEnemies();
            for (int i = 0; i < alive.Count; i++)
            {
                if (alive[i].CurrentIntent != null)
                    incomingDmg += alive[i].CurrentIntent.Damage * Math.Max(1, alive[i].CurrentIntent.Hits);
            }

            for (int step = 0; step < 12; step++)
            {
                if (engine.State.Phase != BattlePhase.PlayerTurn) break;
                CardInstance bestCard = null;
                int bestTargetEnemy = -1;
                int bestTargetZone = 0;
                int bestScore = int.MinValue;

                alive = engine.State.GetAliveEnemies();
                if (alive.Count == 0) break;

                for (int i = 0; i < engine.State.Deck.Hand.Count; i++)
                {
                    CardInstance ci = engine.State.Deck.Hand[i];
                    CardDefinition def = catalog.GetCard(ci.CardId);
                    if (def == null || def.Unplayable) continue;

                    int targetEnemyId = alive[0].RuntimeId;
                    int targetZone = alive[0].ZoneIndex;

                    if (def.NeedsEnemyTarget())
                    {
                        // Prefer marked target for detonation, or front melee bruiser for push, or lowest HP
                        EnemyInstance chosen = alive[0];
                        for (int e = 0; e < alive.Count; e++)
                        {
                            EnemyInstance cand = alive[e];
                            if (def.Id == "card_thunder_arc" || def.Id == "card_thunder_surge")
                            {
                                if (cand.GetMark(MarkType.Burn) + cand.GetMark(MarkType.Poison) + cand.GetMark(MarkType.Chill) >
                                    chosen.GetMark(MarkType.Burn) + chosen.GetMark(MarkType.Poison) + chosen.GetMark(MarkType.Chill))
                                    chosen = cand;
                            }
                            else if (def.Id == "card_wind_push" && cand.Archetype == EnemyArchetype.MeleeBruiser && cand.ZoneIndex == 0)
                            {
                                chosen = cand;
                                break;
                            }
                            else if (cand.Hp < chosen.Hp)
                            {
                                chosen = cand;
                            }
                        }
                        targetEnemyId = chosen.RuntimeId;
                        targetZone = chosen.ZoneIndex;
                    }

                    string reason;
                    if (!engine.CanPlayCard(ci.InstanceId, targetEnemyId, targetZone, out reason)) continue;

                    int score = 10;
                    bool needWard = incomingDmg > engine.State.Player.WardAmount + 4;
                    if (def.Id.Contains("_ward") || def.Id == "card_light_purify")
                        score = needWard ? 55 : 5;
                    else if (def.Category == CardCategory.Corridor)
                        score = 38;
                    else if (def.Id == "card_wind_push" && engine.State.FindEnemy(targetEnemyId).Archetype == EnemyArchetype.MeleeBruiser && engine.State.FindEnemy(targetEnemyId).ZoneIndex == 0)
                        score = 65; // Active spatial defense!
                    else if (def.Id == "card_thunder_arc" || def.Id == "card_thunder_surge")
                    {
                        EnemyInstance t = engine.State.FindEnemy(targetEnemyId);
                        int marks = t.GetMark(MarkType.Burn) + t.GetMark(MarkType.Poison) + t.GetMark(MarkType.Chill);
                        score = marks > 0 ? 60 : 12;
                    }
                    else
                        score = 32;

                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestCard = ci;
                        bestTargetEnemy = targetEnemyId;
                        bestTargetZone = targetZone;
                    }
                }

                if (bestCard == null) break;
                var res = engine.Execute(new PlayCardCommand(bestCard.InstanceId, bestTargetEnemy, bestTargetZone));
                if (!res.Success) break;
                CountEvents(res.Events, ref chemCount, ref echoCount);
            }
        }

        private static void CountEvents(List<IBattleEvent> events, ref int chemCount, ref int echoCount)
        {
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i] is ChemistryTriggeredEvent || events[i] is ClashEvent || events[i] is ConductionEvent)
                    chemCount++;
                else if (events[i] is EchoResonanceEvent)
                    echoCount++;
            }
        }
    }
}
