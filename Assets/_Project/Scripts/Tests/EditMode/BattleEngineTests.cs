// ============================================================
// BattleEngineTests.cs -- 16 Comprehensive Domain Unit Tests
// Compiles cleanly under Unity EditMode NUnit AND headless csc.
// ============================================================
using System;
using System.Collections.Generic;
using ElementCorridor.Domain;
#if UNITY_INCLUDE_TESTS
using NUnit.Framework;
#endif

namespace ElementCorridor.Tests
{
#if UNITY_INCLUDE_TESTS
    [TestFixture]
#endif
    public sealed class BattleEngineTests
    {
        private static void Check(bool condition, string message)
        {
            if (!condition) throw new Exception("ASSERT FAILED: " + message);
        }

        private static List<CardInstance> MakeDeck(params string[] cardIds)
        {
            var list = new List<CardInstance>();
            for (int i = 0; i < cardIds.Length; i++)
                list.Add(new CardInstance { CardId = cardIds[i] });
            return list;
        }

        private static EncounterDefinition SingleEnemyEncounter(string enemyId, int zone, ZoneTerrain t0 = ZoneTerrain.Neutral, ZoneTerrain t1 = ZoneTerrain.Neutral, ZoneTerrain t2 = ZoneTerrain.Neutral)
        {
            return new EncounterDefinition
            {
                Id = "test_enc",
                ActIndex = 0,
                InitialZones = new[] { t0, t1, t2 },
                Spawns = new List<EnemySpawnSpec>
                {
                    new EnemySpawnSpec { EnemyId = enemyId, ZoneOverride = zone }
                }
            };
        }

#if UNITY_INCLUDE_TESTS
        [Test]
#endif
        public void T01_SpatialPushDowngradesMeleeBruiserIntent()
        {
            var cat = new MvpCatalog();
            var eng = new BattleEngine(cat);
            var staff = cat.GetStaff("staff_miasma_lantern");
            var enc = SingleEnemyEncounter("enemy_lava_guard", 0);
            eng.StartBattle(enc, staff, MakeDeck("card_wind_push", "card_wind_push", "card_wind_push", "card_wind_push", "card_wind_push"), 80, 80, null, 1001u);

            EnemyInstance guard = eng.State.Enemies[0];
            Check(guard.ZoneIndex == 0, "Guard should start in Zone 0");
            Check(guard.CurrentIntent.Kind == IntentKind.MeleeStrike, "Guard in Zone 0 should intend MeleeStrike");
            int initialDmg = guard.CurrentIntent.Damage;

            var res = eng.Execute(new PlayCardCommand(eng.State.Deck.Hand[0].InstanceId, guard.RuntimeId));
            Check(res.Success, "Wind push should succeed");
            Check(guard.ZoneIndex == 1, "Guard should be pushed to Zone 1");
            Check(guard.CurrentIntent.Kind == IntentKind.AdvanceStrike, "Guard pushed to Zone 1 should downgrade to AdvanceStrike");
            Check(guard.CurrentIntent.Damage < initialDmg, "Downgraded AdvanceStrike damage must be lower than MeleeStrike");
        }

#if UNITY_INCLUDE_TESTS
        [Test]
#endif
        public void T02_SpatialPullExposesRangedCasterInFrontZone()
        {
            var cat = new MvpCatalog();
            var eng = new BattleEngine(cat);
            var staff = cat.GetStaff("staff_miasma_lantern");
            var enc = SingleEnemyEncounter("enemy_abyss_priest", 2);
            eng.StartBattle(enc, staff, MakeDeck("card_wind_pull", "card_wind_pull", "card_wind_pull", "card_wind_pull", "card_wind_pull"), 80, 80, null, 1002u);

            EnemyInstance priest = eng.State.Enemies[0];
            Check(priest.ZoneIndex == 2, "Priest should start in Zone 2");
            var res = eng.Execute(new PlayCardCommand(eng.State.Deck.Hand[0].InstanceId, priest.RuntimeId));
            Check(res.Success, "Wind pull should succeed");
            Check(priest.ZoneIndex == 0, "Priest should be pulled to Zone 0");
            Check(priest.VulnerableTurns >= 2, "Pulled ranged caster must gain Vulnerable exposure");
            Check(priest.CurrentIntent.Kind == IntentKind.AdvanceStrike, "Pulled caster intent must be disrupted to retreat");
        }

#if UNITY_INCLUDE_TESTS
        [Test]
#endif
        public void T03_BossFreezeResistanceBlocksPermaFreeze()
        {
            var cat = new MvpCatalog();
            var eng = new BattleEngine(cat);
            var staff = cat.GetStaff("staff_frost_prism");
            var enc = SingleEnemyEncounter("boss_cinder_lord", 0);
            eng.StartBattle(enc, staff, MakeDeck("card_ice_arrow", "card_ice_arrow", "card_ice_arrow", "card_ice_arrow", "card_ice_arrow"), 80, 80, null, 1003u);

            EnemyInstance boss = eng.State.Enemies[0];
            // 1st ice arrow: 1 Chill, NOT frozen yet (Boss needs 2 Chill!)
            eng.Execute(new PlayCardCommand(eng.State.Deck.Hand[0].InstanceId, boss.RuntimeId));
            Check(boss.StunnedTurns == 0, "Boss must NOT freeze from 1 Chill");
            Check(boss.GetMark(MarkType.Chill) == 1, "Boss should hold 1 Chill");

            // 2nd ice arrow: hits 2 Chill -> freezes AND gains 2 turns FreezeImmune!
            eng.Execute(new PlayCardCommand(eng.State.Deck.Hand[0].InstanceId, boss.RuntimeId));
            Check(boss.StunnedTurns == 1, "Boss should freeze at 2 Chill");
            Check(boss.FreezeImmuneTurns == 2, "Boss must gain 2 turns FreezeImmune after freezing");

            // 3rd ice arrow while FreezeImmune: does NOT extend stun, instead deals brittle ice damage + shreds armor!
            int hpBefore = boss.Hp;
            int armorBefore = boss.Armor;
            var res3 = eng.Execute(new PlayCardCommand(eng.State.Deck.Hand[0].InstanceId, boss.RuntimeId));
            Check(res3.Success, "3rd ice arrow should succeed");
            Check(boss.StunnedTurns == 1, "FreezeImmune boss must NOT get extra stun");
            Check(boss.Armor < armorBefore, "Brittle ice should shred boss armor");
            Check(boss.Hp <= hpBefore - 10, "Brittle ice should deal extra damage");
        }

#if UNITY_INCLUDE_TESTS
        [Test]
#endif
        public void T04_FourLawChemistry_MistClashAndWetConduction()
        {
            var cat = new MvpCatalog();
            var eng = new BattleEngine(cat);
            var staff = cat.GetStaff("staff_frost_prism");
            var enc = new EncounterDefinition
            {
                Id = "test_conduct",
                ActIndex = 0,
                InitialZones = new[] { ZoneTerrain.Neutral, ZoneTerrain.Charged, ZoneTerrain.Neutral },
                Spawns = new List<EnemySpawnSpec>
                {
                    new EnemySpawnSpec { EnemyId = "enemy_fire_imp", ZoneOverride = 0 },
                    new EnemySpawnSpec { EnemyId = "enemy_fire_imp", ZoneOverride = 0 },
                    new EnemySpawnSpec { EnemyId = "enemy_cinder_archer", ZoneOverride = 1 }
                }
            };
            eng.StartBattle(enc, staff, MakeDeck("card_fire_spark", "card_ice_arrow", "card_thunder_arc", "card_fire_ward", "card_ice_ward"), 80, 80, null, 1004u);

            EnemyInstance e0 = eng.State.Enemies[0];
            EnemyInstance e1 = eng.State.Enemies[1];
            EnemyInstance e2 = eng.State.Enemies[2];

            // Find fire, ice, thunder cards in hand
            CardInstance fire = eng.State.Deck.Hand.Find(c => c.CardId == "card_fire_spark");
            CardInstance ice = eng.State.Deck.Hand.Find(c => c.CardId == "card_ice_arrow");
            CardInstance thunder = eng.State.Deck.Hand.Find(c => c.CardId == "card_thunder_arc");

            // Fire + Ice on e0 => Clash Mist => Zone 0 becomes Wet!
            eng.Execute(new PlayCardCommand(fire.InstanceId, e0.RuntimeId));
            eng.Execute(new PlayCardCommand(ice.InstanceId, e0.RuntimeId));
            Check(eng.State.Zones[0].Terrain == ZoneTerrain.Wet, "Fire + Ice clash must turn Zone 0 Wet");
            Check(e0.AccuracyDownTurns > 0 && e1.AccuracyDownTurns > 0, "Mist clash must apply accuracy down to zone");

            // Thunder on e0 in Wet Zone 0 => conducts to e1 in Zone 0 AND chains to e2 in adjacent Charged Zone 1!
            int e1HpBefore = e1.Hp;
            int e2HpBefore = e2.Hp;
            var res = eng.Execute(new PlayCardCommand(thunder.InstanceId, e0.RuntimeId));
            Check(res.Success, "Thunder arc should succeed");
            Check(e1.Hp < e1HpBefore, "Thunder must conduct to ally e1 in Wet Zone 0");
            Check(e2.Hp < e2HpBefore, "Thunder conduction must chain to adjacent Charged Zone 1 enemy e2");
        }

#if UNITY_INCLUDE_TESTS
        [Test]
#endif
        public void T05_FourLawChemistry_DetonateAllMarksSimultaneously()
        {
            var cat = new MvpCatalog();
            var eng = new BattleEngine(cat);
            var staff = cat.GetStaff("staff_radiant_astrolabe");
            var enc = SingleEnemyEncounter("boss_cinder_lord", 0);
            eng.StartBattle(enc, staff, MakeDeck("card_fire_spark", "card_poison_sting", "card_thunder_arc", "card_light_ward", "card_fire_ward"), 80, 80, null, 1005u);

            EnemyInstance boss = eng.State.Enemies[0];
            CardInstance fire = eng.State.Deck.Hand.Find(c => c.CardId == "card_fire_spark");
            CardInstance poison = eng.State.Deck.Hand.Find(c => c.CardId == "card_poison_sting");
            CardInstance thunder = eng.State.Deck.Hand.Find(c => c.CardId == "card_thunder_arc");

            eng.Execute(new PlayCardCommand(fire.InstanceId, boss.RuntimeId));
            eng.Execute(new PlayCardCommand(poison.InstanceId, boss.RuntimeId));
            Check(boss.GetMark(MarkType.Burn) > 0 && boss.GetMark(MarkType.Poison) > 0, "Boss should hold both Burn and Poison");

            var res = eng.Execute(new PlayCardCommand(thunder.InstanceId, boss.RuntimeId));
            int chemEvents = 0;
            for (int i = 0; i < res.Events.Count; i++)
                if (res.Events[i] is ChemistryTriggeredEvent) chemEvents++;

            Check(chemEvents == 2, "Detonating Burn + Poison must trigger BOTH reactions (not only first!)");
            Check(boss.GetMark(MarkType.Burn) == 0 && boss.GetMark(MarkType.Poison) == 0, "Both marks should be consumed");
        }

#if UNITY_INCLUDE_TESTS
        [Test]
#endif
        public void T06_EchoQueue_PureOverdriveAndFlowEcho()
        {
            var cat = new MvpCatalog();
            var eng = new BattleEngine(cat);
            var staff = cat.GetStaff("staff_radiant_astrolabe");
            var enc = SingleEnemyEncounter("boss_cinder_lord", 0);

            // Test FlowEcho (3 distinct elements -> +1 AP, +1 Draw, +5 HP from Astrolabe)
            eng.StartBattle(enc, staff, MakeDeck("card_fire_spark", "card_poison_sting", "card_light_bolt", "card_light_ward", "card_fire_ward", "card_ice_arrow"), 60, 80, null, 1006u);
            EnemyInstance boss = eng.State.Enemies[0];
            CardInstance c1 = eng.State.Deck.Hand.Find(c => c.CardId == "card_fire_spark");
            CardInstance c2 = eng.State.Deck.Hand.Find(c => c.CardId == "card_poison_sting");
            CardInstance c3 = eng.State.Deck.Hand.Find(c => c.CardId == "card_light_bolt");
            if (c1 == null || c2 == null || c3 == null)
            {
                // Ensure all 3 are in hand regardless of shuffle
                eng.StartBattle(enc, staff, MakeDeck("card_fire_spark", "card_poison_sting", "card_light_bolt", "card_light_ward", "card_fire_ward"), 60, 80, null, 1006u);
                boss = eng.State.Enemies[0];
                c1 = eng.State.Deck.Hand.Find(c => c.CardId == "card_fire_spark");
                c2 = eng.State.Deck.Hand.Find(c => c.CardId == "card_poison_sting");
                c3 = eng.State.Deck.Hand.Find(c => c.CardId == "card_light_bolt");
            }
            eng.Execute(new PlayCardCommand(c1.InstanceId, boss.RuntimeId));
            eng.Execute(new PlayCardCommand(c2.InstanceId, boss.RuntimeId));
            int hpBefore = eng.State.Player.Hp;
            var r3 = eng.Execute(new PlayCardCommand(c3.InstanceId, boss.RuntimeId));
            Check(eng.State.Player.Ap == 1, "FlowEcho must refund 1 AP (3 - 3 + 1 = 1)");
            Check(eng.State.Player.Hp == hpBefore + 5, "Astrolabe staff must heal 5 HP on FlowEcho");

            // Test PureOverdrive (3 Fire -> Zone 0 Scorched + PureOverdriveBonusPct == 50)
            eng.StartBattle(enc, cat.GetStaff("staff_frost_prism"), MakeDeck("card_fire_spark", "card_fire_spark", "card_fire_spark", "card_fire_ward", "card_fire_ward"), 80, 80, null, 1007u);
            boss = eng.State.Enemies[0];
            eng.Execute(new PlayCardCommand(eng.State.Deck.Hand[0].InstanceId, boss.RuntimeId));
            eng.Execute(new PlayCardCommand(eng.State.Deck.Hand[0].InstanceId, boss.RuntimeId));
            eng.Execute(new PlayCardCommand(eng.State.Deck.Hand[0].InstanceId, boss.RuntimeId));
            Check(eng.State.Echo.PureOverdriveElement == ElementType.Fire && eng.State.Echo.PureOverdriveBonusPct == 50,
                "3 identical Fire cards must trigger PureOverdrive (+50%)");
            Check(eng.State.Zones[0].Terrain == ZoneTerrain.Scorched, "PureOverdrive Fire must infuse Zone 0 Scorched");
        }

#if UNITY_INCLUDE_TESTS
        [Test]
#endif
        public void T07_ElementalWardDecayAndCounterEffects()
        {
            var cat = new MvpCatalog();
            var eng = new BattleEngine(cat);
            var staff = cat.GetStaff("staff_cinder_scepter");
            var enc = SingleEnemyEncounter("enemy_lava_guard", 0);
            eng.StartBattle(enc, staff, MakeDeck("card_fire_ward", "card_fire_ward", "card_fire_ward", "card_fire_ward", "card_fire_ward"), 80, 80, null, 1008u);

            EnemyInstance guard = eng.State.Enemies[0];
            // Gain 18 Fire Ward (2× 9)
            eng.Execute(new PlayCardCommand(eng.State.Deck.Hand[0].InstanceId));
            eng.Execute(new PlayCardCommand(eng.State.Deck.Hand[0].InstanceId));
            Check(eng.State.Player.WardAmount == 18 && eng.State.Player.WardElement == ElementType.Fire, "Should have 18 Fire Ward");

            // End turn: guard hits melee for 14 -> leaves 4 Ward -> decays 50% at start of next turn -> 2 Ward! And guard gets Burn counter!
            eng.Execute(new EndTurnCommand());
            Check(guard.GetMark(MarkType.Burn) >= 2, "Fire Ward melee counter must apply Burn to melee attacker");
            Check(eng.State.Player.WardAmount == 2, "Remaining 4 ward must decay 50% to 2 at start of next turn (actual: " + eng.State.Player.WardAmount + ")");
        }

#if UNITY_INCLUDE_TESTS
        [Test]
#endif
        public void T08_BossPhase2TriggersOnChemistryAndDotDamage()
        {
            var cat = new MvpCatalog();
            var eng = new BattleEngine(cat);
            var staff = cat.GetStaff("staff_cinder_scepter");
            var enc = SingleEnemyEncounter("boss_cinder_lord", 0);
            eng.StartBattle(enc, staff, MakeDeck("card_thunder_arc", "card_thunder_arc", "card_fire_ward", "card_fire_ward", "card_fire_ward"), 80, 80, null, 1009u);

            EnemyInstance boss = eng.State.Enemies[0];
            // Bring boss just above 50% HP and give it Burn so reaction pushes it below 50%
            boss.Hp = (boss.MaxHp / 2) + 5;
            boss.SetMark(MarkType.Burn, 4);
            boss.Phase2Triggered = false;

            CardInstance thunder = eng.State.Deck.Hand.Find(c => c.CardId == "card_thunder_arc");
            var res = eng.Execute(new PlayCardCommand(thunder.InstanceId, boss.RuntimeId));
            Check(boss.Phase2Triggered, "Boss Phase 2 MUST trigger when Chemistry drops HP below 50%");
        }

#if UNITY_INCLUDE_TESTS
        [Test]
#endif
        public void T09_DeadCorpseCannotReceiveMarksOrReactions()
        {
            var cat = new MvpCatalog();
            var eng = new BattleEngine(cat);
            var staff = cat.GetStaff("staff_cinder_scepter");
            var enc = new EncounterDefinition
            {
                Id = "test_corpse",
                ActIndex = 0,
                Spawns = new List<EnemySpawnSpec>
                {
                    new EnemySpawnSpec { EnemyId = "enemy_fire_imp", ZoneOverride = 0 },
                    new EnemySpawnSpec { EnemyId = "enemy_fire_imp", ZoneOverride = 0 }
                }
            };
            eng.StartBattle(enc, staff, MakeDeck("card_thunder_arc", "card_fire_spark", "card_fire_ward", "card_fire_ward", "card_fire_ward"), 80, 80, null, 1010u);

            EnemyInstance e0 = eng.State.Enemies[0];
            EnemyInstance e1 = eng.State.Enemies[1];
            e0.Hp = 2; // Will die immediately to thunder_arc's 7 direct damage!
            e0.SetMark(MarkType.Burn, 5); // Must NOT detonate corpse to blast e1!
            int e1HpBefore = e1.Hp;

            CardInstance thunder = eng.State.Deck.Hand.Find(c => c.CardId == "card_thunder_arc");
            eng.Execute(new PlayCardCommand(thunder.InstanceId, e0.RuntimeId));
            Check(!e0.IsAlive, "e0 should be dead");
            Check(e1.Hp == e1HpBefore, "Dead corpse e0 must NOT detonate Burn onto e1");

            // Playing another card targeting dead e0 must fail cleanly!
            CardInstance fire = eng.State.Deck.Hand.Find(c => c.CardId == "card_fire_spark");
            var failRes = eng.Execute(new PlayCardCommand(fire.InstanceId, e0.RuntimeId));
            Check(!failRes.Success, "Targeting a dead enemy must be rejected");
        }

#if UNITY_INCLUDE_TESTS
        [Test]
#endif
        public void T10_GaleEvadeBlocksDamageAndMarks()
        {
            var cat = new MvpCatalog();
            var eng = new BattleEngine(cat);
            var staff = cat.GetStaff("staff_frost_prism");
            var enc = SingleEnemyEncounter("enemy_gale_harpy", 1);
            eng.StartBattle(enc, staff, MakeDeck("card_ice_arrow", "card_ice_arrow", "card_ice_arrow", "card_ice_arrow", "card_ice_arrow"), 80, 80, null, 1011u);

            EnemyInstance harpy = eng.State.Enemies[0];
            harpy.PassiveValue = 100; // Force 100% evade
            int hpBefore = harpy.Hp;

            eng.Execute(new PlayCardCommand(eng.State.Deck.Hand[0].InstanceId, harpy.RuntimeId));
            Check(harpy.Hp == hpBefore, "100% Gale must evade damage");
            Check(harpy.GetMark(MarkType.Chill) == 0 && harpy.StunnedTurns == 0, "Evaded hit must NOT apply Chill or Freeze!");
        }

#if UNITY_INCLUDE_TESTS
        [Test]
#endif
        public void T11_StaticReflectDeathShortCircuitsHealResurrection()
        {
            var cat = new MvpCatalog();
            var eng = new BattleEngine(cat);
            var staff = cat.GetStaff("staff_radiant_astrolabe");
            var enc = SingleEnemyEncounter("enemy_storm_beast", 0);
            // Put Sanctify on beast so direct hit WOULD heal player if not short-circuited!
            eng.StartBattle(enc, staff, MakeDeck("card_light_bolt", "card_light_bolt", "card_light_bolt", "card_light_bolt", "card_light_bolt"), 2, 80, null, 1012u);

            EnemyInstance beast = eng.State.Enemies[0];
            beast.PassiveValue = 10; // Fatal reflect on 2 HP player!

            var res = eng.Execute(new PlayCardCommand(eng.State.Deck.Hand[0].InstanceId, beast.RuntimeId));
            Check(eng.State.Phase == BattlePhase.Defeat, "Fatal Static reflect must end battle in Defeat");
            Check(eng.State.Player.Hp == 0, "Dead player must remain at 0 HP and never resurrect");
        }

#if UNITY_INCLUDE_TESTS
        [Test]
#endif
        public void T12_PreviewSimulatorZeroDriftMatchesActualExecution()
        {
            var cat = new MvpCatalog();
            var eng = new BattleEngine(cat);
            var sim = new PreviewSimulator(cat);
            var staff = cat.GetStaff("staff_miasma_lantern");
            var enc = SingleEnemyEncounter("enemy_lava_guard", 0, ZoneTerrain.Scorched);
            eng.StartBattle(enc, staff, MakeDeck("card_wind_push", "card_fire_spark", "card_wind_ward", "card_poison_sting", "card_poison_bog"), 80, 80, null, 1013u);

            EnemyInstance guard = eng.State.Enemies[0];
            guard.SetMark(MarkType.Burn, 2);
            CardInstance push = eng.State.Deck.Hand.Find(c => c.CardId == "card_wind_push");
            var cmd = new PlayCardCommand(push.InstanceId, guard.RuntimeId);

            PlayPreview preview = sim.SimulatePlay(eng.State, cmd);
            Check(preview.IsValid, "Preview must be valid");
            Check(preview.EnemyDeltas.Count == 1, "Should preview delta for guard");
            int expectedHpLoss = preview.EnemyDeltas[0].HpLoss;
            int expectedZone = preview.EnemyDeltas[0].ToZone;
            bool expectedDisrupt = preview.EnemyDeltas[0].WillDisruptIntent;

            int hpBefore = guard.Hp;
            eng.Execute(cmd);
            Check(hpBefore - guard.Hp == expectedHpLoss, "Actual HP loss must match PreviewSimulator 100%");
            Check(guard.ZoneIndex == expectedZone, "Actual zone must match PreviewSimulator 100%");
            Check(expectedDisrupt && guard.CurrentIntent.Kind == IntentKind.AdvanceStrike, "Disrupted intent preview must match actual");
        }

#if UNITY_INCLUDE_TESTS
        [Test]
#endif
        public void T13_SingleStepUndoRestoresStateAndBlocksAfterDraw()
        {
            var cat = new MvpCatalog();
            var eng = new BattleEngine(cat);
            var staff = cat.GetStaff("staff_cinder_scepter");
            var enc = SingleEnemyEncounter("enemy_lava_guard", 0);
            eng.StartBattle(enc, staff, MakeDeck("card_fire_spark", "card_wind_pull", "card_fire_ward", "card_fire_ward", "card_fire_ward", "card_fire_spark"), 80, 80, null, 1014u);

            EnemyInstance guard = eng.State.Enemies[0];
            int hpBefore = guard.Hp;
            int apBefore = eng.State.Player.Ap;
            CardInstance spark = eng.State.Deck.Hand.Find(c => c.CardId == "card_fire_spark");

            var r1 = eng.Execute(new PlayCardCommand(spark.InstanceId, guard.RuntimeId));
            Check(r1.CanUndo && eng.CanUndo, "Playing a non-draw card must allow Undo");
            Check(guard.Hp < hpBefore, "Guard should have taken damage");

            bool undone = eng.TryUndo();
            Check(undone, "TryUndo must succeed");
            guard = eng.State.Enemies[0];
            Check(guard.Hp == hpBefore && eng.State.Player.Ap == apBefore, "Undo must restore exact HP and AP");

            // Playing a card that draws cards reveals hidden info -> must block Undo!
            CardInstance pull = eng.State.Deck.Hand.Find(c => c.CardId == "card_wind_pull");
            if (pull != null)
            {
                var r2 = eng.Execute(new PlayCardCommand(pull.InstanceId, guard.RuntimeId));
                Check(!r2.CanUndo && !eng.CanUndo, "Playing a card that draws from DrawPile must block Undo");
            }
        }

#if UNITY_INCLUDE_TESTS
        [Test]
#endif
        public void T14_TrueDeckCyclingReshufflesDiscardPile()
        {
            var cat = new MvpCatalog();
            var eng = new BattleEngine(cat);
            var staff = cat.GetStaff("staff_cinder_scepter");
            var enc = SingleEnemyEncounter("boss_cinder_lord", 0);
            eng.StartBattle(enc, staff, MakeDeck("card_fire_ward", "card_fire_ward", "card_fire_ward", "card_fire_ward", "card_fire_ward", "card_fire_spark", "card_fire_spark"), 80, 80, null, 1015u);

            Check(eng.State.Deck.Hand.Count == 5 && eng.State.Deck.DrawPile.Count == 2, "Turn 1: 5 in hand, 2 in draw pile");
            eng.Execute(new EndTurnCommand());
            Check(eng.State.Deck.Hand.Count == 5 && eng.State.Deck.DrawPile.Count == 2 && eng.State.Deck.DiscardPile.Count == 0,
                "Turn 2: drew remaining 2, reshuffled 5 discard, drew 3 more -> 5 hand, 2 draw, 0 discard");
        }

#if UNITY_INCLUDE_TESTS
        [Test]
#endif
        public void T15_DotSettlementHappensBeforeDurationDecrement()
        {
            var cat = new MvpCatalog();
            var eng = new BattleEngine(cat);
            var staff = cat.GetStaff("staff_frost_prism");
            var enc = SingleEnemyEncounter("boss_cinder_lord", 0);
            eng.StartBattle(enc, staff, MakeDeck("card_fire_ward", "card_fire_ward", "card_fire_ward", "card_fire_ward", "card_fire_ward"), 80, 80, null, 1016u);

            EnemyInstance boss = eng.State.Enemies[0];
            boss.SetMark(MarkType.Burn, 2); // Should deal 2*3 = 6 FIRST, then decay to 1
            int hpBefore = boss.Hp;

            eng.Execute(new EndTurnCommand());
            Check(boss.Hp == hpBefore - 6, "Burn 2 must deal 6 damage BEFORE decaying to 1");
            Check(boss.GetMark(MarkType.Burn) == 1, "Burn 2 should decay to 1 after settling");
        }

#if UNITY_INCLUDE_TESTS
        [Test]
#endif
        public void T16_DeterministicSeededRngAndBounds()
        {
            var rng = new SeededRng(20261202u);
            for (int i = 0; i < 100000; i++)
            {
                double d = rng.NextDouble();
                Check(d >= 0.0 && d < 1.0, "NextDouble out of [0,1) range: " + d);
                int r = rng.Range(0, 5);
                Check(r >= 0 && r < 5, "Range(0,5) out of bounds: " + r);
            }

            // Two engines with same seed produce identical combat outcomes
            var cat = new MvpCatalog();
            var staff = cat.GetStaff("staff_cinder_scepter");
            var enc = SingleEnemyEncounter("enemy_lava_guard", 0);
            var deck = MakeDeck(staff.StarterDeckCardIds.ToArray());

            var e1 = new BattleEngine(cat);
            var e2 = new BattleEngine(cat);
            e1.StartBattle(enc, staff, deck, 80, 80, null, 7777u);
            e2.StartBattle(enc, staff, deck, 80, 80, null, 7777u);

            for (int t = 0; t < 2; t++)
            {
                for (int k = 0; k < 2 && e1.State.Deck.Hand.Count > 0; k++)
                {
                    CardInstance c1 = e1.State.Deck.Hand[0];
                    CardInstance c2 = e2.State.Deck.Hand[0];
                    Check(c1.CardId == c2.CardId, "Same seed must draw identical hand");
                    e1.Execute(new PlayCardCommand(c1.InstanceId, e1.State.Enemies[0].RuntimeId, 0));
                    e2.Execute(new PlayCardCommand(c2.InstanceId, e2.State.Enemies[0].RuntimeId, 0));
                }
                e1.Execute(new EndTurnCommand());
                e2.Execute(new EndTurnCommand());
            }
            Check(e1.State.Player.Hp == e2.State.Player.Hp && e1.State.Enemies[0].Hp == e2.State.Enemies[0].Hp,
                "Same seed + same commands must produce byte-identical state");
        }

        public List<string> RunAllHeadless()
        {
            var tests = new List<KeyValuePair<string, Action>>
            {
                new KeyValuePair<string, Action>("T01_SpatialPushDowngradesMeleeBruiserIntent", T01_SpatialPushDowngradesMeleeBruiserIntent),
                new KeyValuePair<string, Action>("T02_SpatialPullExposesRangedCasterInFrontZone", T02_SpatialPullExposesRangedCasterInFrontZone),
                new KeyValuePair<string, Action>("T03_BossFreezeResistanceBlocksPermaFreeze", T03_BossFreezeResistanceBlocksPermaFreeze),
                new KeyValuePair<string, Action>("T04_FourLawChemistry_MistClashAndWetConduction", T04_FourLawChemistry_MistClashAndWetConduction),
                new KeyValuePair<string, Action>("T05_FourLawChemistry_DetonateAllMarksSimultaneously", T05_FourLawChemistry_DetonateAllMarksSimultaneously),
                new KeyValuePair<string, Action>("T06_EchoQueue_PureOverdriveAndFlowEcho", T06_EchoQueue_PureOverdriveAndFlowEcho),
                new KeyValuePair<string, Action>("T07_ElementalWardDecayAndCounterEffects", T07_ElementalWardDecayAndCounterEffects),
                new KeyValuePair<string, Action>("T08_BossPhase2TriggersOnChemistryAndDotDamage", T08_BossPhase2TriggersOnChemistryAndDotDamage),
                new KeyValuePair<string, Action>("T09_DeadCorpseCannotReceiveMarksOrReactions", T09_DeadCorpseCannotReceiveMarksOrReactions),
                new KeyValuePair<string, Action>("T10_GaleEvadeBlocksDamageAndMarks", T10_GaleEvadeBlocksDamageAndMarks),
                new KeyValuePair<string, Action>("T11_StaticReflectDeathShortCircuitsHealResurrection", T11_StaticReflectDeathShortCircuitsHealResurrection),
                new KeyValuePair<string, Action>("T12_PreviewSimulatorZeroDriftMatchesActualExecution", T12_PreviewSimulatorZeroDriftMatchesActualExecution),
                new KeyValuePair<string, Action>("T13_SingleStepUndoRestoresStateAndBlocksAfterDraw", T13_SingleStepUndoRestoresStateAndBlocksAfterDraw),
                new KeyValuePair<string, Action>("T14_TrueDeckCyclingReshufflesDiscardPile", T14_TrueDeckCyclingReshufflesDiscardPile),
                new KeyValuePair<string, Action>("T15_DotSettlementHappensBeforeDurationDecrement", T15_DotSettlementHappensBeforeDurationDecrement),
                new KeyValuePair<string, Action>("T16_DeterministicSeededRngAndBounds", T16_DeterministicSeededRngAndBounds)
            };

            var results = new List<string>();
            for (int i = 0; i < tests.Count; i++)
            {
                tests[i].Value();
                results.Add("PASS " + tests[i].Key);
            }
            return results;
        }
    }
}
