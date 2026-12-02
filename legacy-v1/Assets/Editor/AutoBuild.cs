// ============================================================
// AutoBuild.cs —— 一键生成全部数据资产与场景（Editor）
// 菜单：元素回廊 > 一键构建全部
// 批处理：Unity -batchmode -executeMethod ElementCorridor.Editor.AutoBuild.BuildAll -quit
// ============================================================
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ElementCorridor.Editor
{
    public static class AutoBuild
    {
        const string CardsDir = "Assets/Data/Cards";
        const string EnemiesDir = "Assets/Data/Enemies";
        const string DbPath = "Assets/Data/GameDatabase.asset";
        const string ScenePath = "Assets/Scenes/Main.unity";

        static Dictionary<string, CardData> _cards = new Dictionary<string, CardData>();
        static Dictionary<string, EnemyData> _enemies = new Dictionary<string, EnemyData>();

        [MenuItem("元素回廊/一键构建全部")]
        public static void BuildAll()
        {
            EnsureProjectSettings();
            EnsureFolders();
            BuildCards();
            BuildEnemies();
            BuildDatabase();
            WireArt();
            BuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("元素回廊：一键构建完成。");
        }

        static void EnsureProjectSettings()
        {
            var ps = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0];
            var so = new SerializedObject(ps);
            var prop = so.FindProperty("activeInputHandler");
            if (prop != null && prop.intValue != 2)
            {
                prop.intValue = 2;   // Both：旧 Input 与 Input System 同时启用
                so.ApplyModifiedProperties();
            }
        }

        static void EnsureFolders()
        {
            CreateFolder("Assets", "Data");
            CreateFolder("Assets/Data", "Cards");
            CreateFolder("Assets/Data", "Enemies");
            if (!Directory.Exists("Assets/Art/Enemies2")) Directory.CreateDirectory("Assets/Art/Enemies2");
            if (!Directory.Exists("Assets/Scenes")) Directory.CreateDirectory("Assets/Scenes");
        }

        static void CreateFolder(string parent, string name)
        {
            if (!Directory.Exists(parent + "/" + name))
                AssetDatabase.CreateFolder(parent, name);
        }

        // ===== 卡牌 =====
        static void BuildCards()
        {
            Card("打击", ElementType.None, CardType.Attack, 1, 7, 0, 0, 0, false, ElementType.None, 0, 0, 0,
                "对目标 7 伤害", "对单个目标造成 7 点伤害。无属性基础攻击牌，AP 1。");

            Card("火·焚尽", ElementType.Fire, CardType.Attack, 1, 16, 0, 0, 14, false, ElementType.Fire, 0, 0, 0,
                "16 伤害，施加灼烧(每回合5)",
                "造成 16 点伤害，并施加【灼烧】：目标每回合扣 5 生命，持续 3 回合。");

            Card("冰·凛冬", ElementType.Ice, CardType.Attack, 1, 12, 2, 0, 14, false, ElementType.Ice, 0, 0, 0,
                "对2敌各12伤害+冻结印记",
                "对 2 个敌人各造成 12 点伤害，并施加【冻结】：目标被跳过 1 次行动。");

            Card("毒·蚀咬", ElementType.Poison, CardType.Attack, 1, 10, 0, 0, 14, false, ElementType.None, 2, 0, 0,
                "10 伤害，中毒2层",
                "造成 10 点伤害，施加【中毒】2 层：每回合每层扣 4，最高 5 层。");

            Card("雷·电弧", ElementType.Thunder, CardType.Attack, 1, 9, 0, 0, 12, false, ElementType.None, 0, 1, 0,
                "9 伤害，引爆印记触发联动",
                "造成 9 点伤害，并引爆目标印记，例如灼烧+雷=【过载】30 范围伤害。");

            Card("风·疾掠", ElementType.Wind, CardType.Attack, 1, 8, 0, 0, 12, false, ElementType.None, 0, 1, 0,
                "8 伤害，风系引爆联动",
                "造成 8 点伤害，并引爆印记，例如灼烧+风=【焚风】灼烧扩散并增强。");

            Card("雷·落雷", ElementType.Thunder, CardType.Special, 2, 11, 3, 0, 18, false, ElementType.None, 0, 1, 0,
                "对3敌各11伤害，可引爆",
                "对 3 个敌人各造成 11 点伤害，并可引爆印记（AP 2 高爆发）。");

            Card("风·风暴", ElementType.Wind, CardType.Special, 2, 8, 3, 0, 18, false, ElementType.None, 0, 1, 0,
                "对3敌各8伤害，可引爆",
                "对 3 个敌人各造成 8 点伤害，并可引爆印记（配合持续印记全屏扩散）。");

            Card("火·爆裂", ElementType.Fire, CardType.Special, 2, 15, 0, 0, 18, true, ElementType.Fire, 0, 0, 0,
                "范围15伤害+灼烧",
                "对所有敌人造成 15 点伤害，并施加【灼烧】。清场与铺火的强力卡。");

            Card("毒·侵蚀", ElementType.Poison, CardType.Special, 1, 8, 0, 0, 15, false, ElementType.None, 3, 0, 0,
                "8 伤害，中毒3层",
                "造成 8 点伤害，并施加【中毒】3 层（每回合每层 4，最高 5 层）。");

            Card("光·圣盾", ElementType.Light, CardType.Defense, 1, 0, 0, 0, 12, false, ElementType.None, 0, 0, 18,
                "获得 18 点护盾",
                "获得 18 点护盾，护盾优先吸收敌人造成的伤害。");

            Card("冰·霜甲", ElementType.Ice, CardType.Defense, 1, 0, 0, 0, 12, false, ElementType.Ice, 0, 0, 12,
                "12 护盾+施加冻结印记",
                "获得 12 点护盾，并施加【冻结】：使目标被跳过 1 次行动。");

            Card("光·圣愈", ElementType.Light, CardType.Recover, 1, 0, 0, 0, 12, false, ElementType.None, 0, 0, 0,
                "恢复 26 点生命",
                "立即恢复 26 点生命。关键回血卡，帮助在持久战中稳住血线。");
        }

        static void Card(string name, ElementType el, CardType type, int ap,
                         int dmg, int extra, int cost, int cardCost, bool fullAoe,
                         ElementType mark, int poison, int trigger, int shield,
                         string desc, string detail)
        {
            // 注意：参数顺序与上面调用保持一致
            var c = ScriptableObject.CreateInstance<CardData>();
            c.cardName = name;
            c.element = el;
            c.cardType = type;
            c.ap = ap;
            c.damage = dmg;
            c.extraTargets = extra;
            c.cost = cardCost;
            c.fullAoe = fullAoe;
            c.mark = mark;
            c.poisonStacks = poison;
            c.trigger = trigger > 0;
            c.shield = shield;
            c.heal = (name == "光·圣愈") ? 26 : 0;
            c.desc = desc;
            c.detail = detail;

            string path = CardsDir + "/" + name + ".asset";
            if (AssetDatabase.LoadAssetAtPath<CardData>(path) != null)
                AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(c, path);
            _cards[name] = c;
        }

        // ===== 敌人：火/水/雷/风/岩/暗，各 2 普通/精英 + 1 Boss =====
        static void BuildEnemies()
        {
            string[] oldNames =
            {
                "石肤兽", "晶簇", "愈者", "潜行者", "守门者", "元素领主·灾厄",
            };
            foreach (var old in oldNames)
            {
                string oldPath = EnemiesDir + "/" + old + ".asset";
                if (AssetDatabase.LoadAssetAtPath<EnemyData>(oldPath) != null)
                    AssetDatabase.DeleteAsset(oldPath);
            }

            // 火：余烬越打越痛，守卫会叠甲
            Enemy("焰苗小鬼", EnemyFaction.Fire, EnemyRole.Minion, 48, 9, 0,
                IntentType.Attack, 0, 0, 0, EnemyPassive.Ember, 2,
                "每次行动后攻击 +2，最多 +10。");
            Enemy("熔岩守卫", EnemyFaction.Fire, EnemyRole.Elite, 95, 14, 4,
                IntentType.Fortify, 3, 6, 0, EnemyPassive.Ember, 2,
                "每次行动后攻击 +2；每 3 回合获得 6 护甲。");
            Enemy("炽焰领主", EnemyFaction.Fire, EnemyRole.Boss, 260, 19, 8,
                IntentType.Charge, 3, 0, 200, EnemyPassive.Ember, 2,
                "半血进入二阶段；蓄力后释放焚天斩。", 50, 4, 4);

            // 水：低血回复，祭司会主动治疗
            Enemy("潮汐侍从", EnemyFaction.Water, EnemyRole.Minion, 58, 10, 2,
                IntentType.Attack, 0, 0, 0, EnemyPassive.Tide, 8,
                "行动后若生命低于 60%，回复 8% 最大生命。");
            Enemy("深海祭司", EnemyFaction.Water, EnemyRole.Elite, 100, 12, 3,
                IntentType.Heal, 2, 20, 0, EnemyPassive.Tide, 8,
                "每 2 回合治疗 20；低血时额外触发潮汐回复。");
            Enemy("渊潮领主", EnemyFaction.Water, EnemyRole.Boss, 290, 20, 10,
                IntentType.Heal, 3, 28, 0, EnemyPassive.Tide, 8,
                "半血进入二阶段；每 3 回合回复 28 生命。", 50, 5, 0);

            // 雷：受击反伤，巨兽连击
            Enemy("电弧游魂", EnemyFaction.Thunder, EnemyRole.Minion, 52, 12, 0,
                IntentType.Attack, 0, 0, 0, EnemyPassive.Static, 3,
                "被卡牌命中时反伤 3。");
            Enemy("雷暴巨兽", EnemyFaction.Thunder, EnemyRole.Elite, 110, 16, 5,
                IntentType.MultiStrike, 3, 3, 0, EnemyPassive.Static, 4,
                "每 3 回合连击 3 次；被命中时反伤 4。");
            Enemy("霆狱领主", EnemyFaction.Thunder, EnemyRole.Boss, 310, 22, 8,
                IntentType.MultiStrike, 3, 4, 0, EnemyPassive.Static, 5,
                "半血进入二阶段；每 3 回合雷狱连击 4 次。", 50, 5, 0);

            // 风：概率闪避，眼与领主多段
            Enemy("裂空羽妖", EnemyFaction.Wind, EnemyRole.Minion, 50, 14, 0,
                IntentType.Attack, 0, 0, 0, EnemyPassive.Gale, 20,
                "20% 概率闪避卡牌伤害。");
            Enemy("飓风之眼", EnemyFaction.Wind, EnemyRole.Elite, 92, 15, 2,
                IntentType.MultiStrike, 3, 3, 0, EnemyPassive.Gale, 25,
                "25% 概率闪避；每 3 回合连击 3 次。");
            Enemy("天穹领主", EnemyFaction.Wind, EnemyRole.Boss, 300, 23, 6,
                IntentType.MultiStrike, 3, 4, 0, EnemyPassive.Gale, 25,
                "半血进入二阶段；每 3 回合裂空连击 4 次。", 50, 4, 0);

            // 岩：行动后叠甲，巨像蓄力
            Enemy("碎岩守卫", EnemyFaction.Rock, EnemyRole.Minion, 80, 11, 8,
                IntentType.Fortify, 3, 5, 0, EnemyPassive.Bulwark, 4,
                "每次行动后获得 4 护甲。");
            Enemy("山岳巨像", EnemyFaction.Rock, EnemyRole.Elite, 150, 16, 12,
                IntentType.Charge, 3, 0, 180, EnemyPassive.Bulwark, 6,
                "每次行动后获得 6 护甲；每 3 回合蓄力重击。");
            Enemy("地脉领主", EnemyFaction.Rock, EnemyRole.Boss, 340, 21, 16,
                IntentType.Charge, 3, 0, 190, EnemyPassive.Bulwark, 8,
                "半血进入二阶段；蓄力后释放地脉崩塌。", 50, 5, 4);

            // 暗：对残血玩家增伤，终焉之主多段
            Enemy("噬影教徒", EnemyFaction.Dark, EnemyRole.Minion, 62, 15, 2,
                IntentType.Attack, 0, 0, 0, EnemyPassive.Dread, 0,
                "对生命低于 50% 的玩家伤害 +25%。");
            Enemy("深渊骑士", EnemyFaction.Dark, EnemyRole.Elite, 120, 18, 6,
                IntentType.Charge, 3, 0, 170, EnemyPassive.Dread, 0,
                "对残血玩家增伤；每 3 回合暗刃重击。");
            Enemy("终焉之主", EnemyFaction.Dark, EnemyRole.Boss, 380, 25, 10,
                IntentType.MultiStrike, 3, 4, 0, EnemyPassive.Dread, 0,
                "半血进入二阶段；每 3 回合终焉连击 4 次。", 50, 6, 0);
        }

        static EnemyData Enemy(string name, EnemyFaction faction, EnemyRole role,
                               int hp, int atk, int armor, IntentType special,
                               int interval, int value, int multPct,
                               EnemyPassive passive, int passiveValue, string mechanic,
                               int phase2HpPct = 0, int phase2Atk = 0, int phase2Armor = 0)
        {
            var e = ScriptableObject.CreateInstance<EnemyData>();
            e.enemyName = name;
            e.faction = faction;
            e.role = role;
            e.hp = hp;
            e.attack = atk;
            e.defense = 0;
            e.armor = armor;
            e.intent = special == IntentType.Attack ? IntentType.Attack : special;
            e.specialIntent = special;
            e.specialInterval = interval > 0 ? interval : 99;
            e.specialValue = value;
            e.specialMultPct = multPct > 0 ? multPct : 160;
            e.passive = passive;
            e.passiveValue = passiveValue;
            e.mechanic = mechanic;
            e.phase2HpPct = phase2HpPct;
            e.phase2AtkBonus = phase2Atk;
            e.phase2ArmorBonus = phase2Armor;

            string path = EnemiesDir + "/" + name + ".asset";
            if (AssetDatabase.LoadAssetAtPath<EnemyData>(path) != null)
                AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(e, path);
            _enemies[name] = e;
            return e;
        }

        // ===== 数据库 =====
        static void BuildDatabase()
        {
            var db = ScriptableObject.CreateInstance<GameDatabase>();
            db.maxHp = 110;
            db.baseAp = 3;
            db.apPerTurn = 3;
            db.handSize = 5;
            db.deckCap = 30;
            db.drawCount = 5;
            db.imprintTurns = 3;
            db.healAfterRoomPct = 0.5f;
            db.bossHp = 300;
            db.bossAttack = 22;
            db.bossDefense = 10;
            db.bossArmor = 12;
            db.bossWaveInterval = 3;
            db.bossMult = 1.15f;

            // 全部卡牌
            db.allCards = new List<CardData>(_cards.Values);
            // 初始卡（运行时按所选元素替换，这里放打击占位）
            db.startDeck = new List<CardData> { _cards["打击"] };
            // 敌人（含六世界 Boss，供图鉴/测试查询）
            db.allEnemies = new List<EnemyData>(_enemies.Values);

            // 六面世界：每个世界 5 个房间 + 1 个守关 Boss
            db.worlds = new List<WorldConfig>
            {
                World("火之回廊", "焰与余烬", EnemyFaction.Fire,
                    _enemies["炽焰领主"], "余烬会强化攻击；半血后进入焚天阶段。",
                    Room("余烬入口", false, ("焰苗小鬼", 0), ("焰苗小鬼", 0)),
                    Room("熔岩回廊", false, ("焰苗小鬼", 0), ("焰苗小鬼", 0), ("焰苗小鬼", 0)),
                    Room("焦土守卫", true, ("熔岩守卫", 0), ("焰苗小鬼", 0)),
                    Room("炽风深处", false, ("焰苗小鬼", 0), ("熔岩守卫", 0)),
                    Room("火种守门", true, ("熔岩守卫", 0), ("焰苗小鬼", 0), ("焰苗小鬼", 0))),

                World("水之回廊", "潮汐与深蓝", EnemyFaction.Water,
                    _enemies["渊潮领主"], "低血时触发潮汐回复；祭司会治疗友军。",
                    Room("潮汐浅滩", false, ("潮汐侍从", 0), ("潮汐侍从", 0)),
                    Room("深蓝回廊", false, ("潮汐侍从", 0), ("潮汐侍从", 0), ("潮汐侍从", 0)),
                    Room("祭司祭坛", true, ("深海祭司", 0), ("潮汐侍从", 0)),
                    Room("渊潮裂隙", false, ("潮汐侍从", 0), ("深海祭司", 0)),
                    Room("深潮守门", true, ("深海祭司", 0), ("潮汐侍从", 0), ("潮汐侍从", 0))),

                World("雷之回廊", "紫电与雷暴", EnemyFaction.Thunder,
                    _enemies["霆狱领主"], "被卡牌命中会反伤；雷暴巨兽会多段连击。",
                    Room("电弧入口", false, ("电弧游魂", 0), ("电弧游魂", 0)),
                    Room("雷暴回廊", false, ("电弧游魂", 0), ("电弧游魂", 0), ("电弧游魂", 0)),
                    Room("巨兽巢穴", true, ("雷暴巨兽", 0), ("电弧游魂", 0)),
                    Room("紫电深处", false, ("电弧游魂", 0), ("雷暴巨兽", 0)),
                    Room("霆狱守门", true, ("雷暴巨兽", 0), ("电弧游魂", 0), ("电弧游魂", 0))),

                World("风之回廊", "裂空与长风", EnemyFaction.Wind,
                    _enemies["天穹领主"], "敌人有概率闪避卡牌；多段攻击考验护盾。",
                    Room("裂空入口", false, ("裂空羽妖", 0), ("裂空羽妖", 0)),
                    Room("长风回廊", false, ("裂空羽妖", 0), ("裂空羽妖", 0), ("裂空羽妖", 0)),
                    Room("风眼祭坛", true, ("飓风之眼", 0), ("裂空羽妖", 0)),
                    Room("天穹裂隙", false, ("裂空羽妖", 0), ("飓风之眼", 0)),
                    Room("天穹守门", true, ("飓风之眼", 0), ("裂空羽妖", 0), ("裂空羽妖", 0))),

                World("岩之回廊", "山岳与地脉", EnemyFaction.Rock,
                    _enemies["地脉领主"], "行动后叠甲，蓄力重击；需要破甲或高爆发。",
                    Room("碎岩入口", false, ("碎岩守卫", 0), ("碎岩守卫", 0)),
                    Room("山岳回廊", false, ("碎岩守卫", 0), ("碎岩守卫", 0), ("碎岩守卫", 0)),
                    Room("巨像座", true, ("山岳巨像", 0), ("碎岩守卫", 0)),
                    Room("地脉深处", false, ("碎岩守卫", 0), ("山岳巨像", 0)),
                    Room("地脉守门", true, ("山岳巨像", 0), ("碎岩守卫", 0), ("碎岩守卫", 0))),

                World("暗之回廊", "终焉与恐惧", EnemyFaction.Dark,
                    _enemies["终焉之主"], "对残血玩家增伤；终焉之主半血后连击。",
                    Room("噬影入口", false, ("噬影教徒", 0), ("噬影教徒", 0)),
                    Room("深渊回廊", false, ("噬影教徒", 0), ("噬影教徒", 0), ("噬影教徒", 0)),
                    Room("骑士厅", true, ("深渊骑士", 0), ("噬影教徒", 0)),
                    Room("终焉深处", false, ("噬影教徒", 0), ("深渊骑士", 0)),
                    Room("终焉守门", true, ("深渊骑士", 0), ("噬影教徒", 0))),
            };

            // 兼容旧逻辑：默认房间/Boss 指向第一世界
            db.rooms = db.worlds[0].rooms;
            db.bossData = db.worlds[0].boss;
            db.bossHp = db.worlds[0].bossHp;
            db.bossAttack = db.worlds[0].bossAttack;
            db.bossDefense = db.worlds[0].bossDefense;
            db.bossArmor = db.worlds[0].bossArmor;
            db.bossWaveInterval = db.worlds[0].bossWaveInterval;

            // 元素联动：U5 配置化，ReactionSystem 直接读这里
            db.reactions = new List<ReactionConfig>
            {
                new ReactionConfig { mark=ElementType.Fire, trigger=ElementType.Thunder,
                    reactionName="过载", damage=30, aoe=true },
                new ReactionConfig { mark=ElementType.Ice, trigger=ElementType.Thunder,
                    reactionName="超导", damage=16, freeze=1, armorPct=0.3f },
                new ReactionConfig { mark=ElementType.Poison, trigger=ElementType.Thunder,
                    reactionName="电解", perStack=6 },
                new ReactionConfig { mark=ElementType.Fire, trigger=ElementType.Wind,
                    reactionName="焚风", spread=ElementType.Fire, markDmg=6 },
                new ReactionConfig { mark=ElementType.Ice, trigger=ElementType.Wind,
                    reactionName="霜暴", damage=10, freeze=1, aoe=true },
                new ReactionConfig { mark=ElementType.Poison, trigger=ElementType.Wind,
                    reactionName="瘴风", spread=ElementType.Poison, markDmgMult=1.5f },
            };

            // 天赋
            db.shopUpgrades = new List<UpgradeConfig>
            {
                new UpgradeConfig { key="life", upgradeName="生命上限", desc="每级永久 +20 最大生命", cost=15, max=3 },
                new UpgradeConfig { key="ap", upgradeName="行动迅捷", desc="每级永久 +1 每回合行动点", cost=30, max=2 },
                new UpgradeConfig { key="dmg", upgradeName="锋锐", desc="每级永久 卡牌伤害 +12%", cost=20, max=3 },
                new UpgradeConfig { key="draw", upgradeName="洞察", desc="每级永久 每回合抽牌 +1", cost=24, max=2 },
            };

            // 解锁
            db.unlockCards = new List<UnlockEntry>
            {
                Unlock("雷·落雷", 12), Unlock("风·风暴", 12), Unlock("火·爆裂", 14),
                Unlock("光·圣盾", 8), Unlock("冰·霜甲", 8), Unlock("光·圣愈", 8), Unlock("毒·侵蚀", 14),
            };

            // Boss 前增益
            db.bossShopBoosts = new List<BossShopBoost>
            {
                new BossShopBoost { key="hp", boostName="生命补给", desc="恢复至满生命", cost=8 },
                new BossShopBoost { key="dmg", boostName="战意", desc="本局卡牌伤害 +25%", cost=15 },
                new BossShopBoost { key="draw", boostName="专注", desc="本局每回合抽牌 +1", cost=18 },
            };

            if (AssetDatabase.LoadAssetAtPath<GameDatabase>(DbPath) != null)
                AssetDatabase.DeleteAsset(DbPath);
            AssetDatabase.CreateAsset(db, DbPath);
        }

        static WorldConfig World(string name, string subtitle, EnemyFaction faction,
                                 EnemyData boss, string mechanic, params RoomConfig[] rooms)
        {
            return new WorldConfig
            {
                worldName = name,
                subtitle = subtitle,
                faction = faction,
                themeColor = EnemyMeta.FactionColor(faction),
                rooms = new List<RoomConfig>(rooms),
                boss = boss,
                bossHp = boss != null ? boss.hp : 300,
                bossAttack = boss != null ? boss.attack : 22,
                bossDefense = boss != null ? boss.defense : 10,
                bossArmor = boss != null ? boss.armor : 12,
                bossWaveInterval = boss != null ? boss.specialInterval : 3,
                mechanic = mechanic,
            };
        }

        static RoomConfig Room(string name, bool elite, params (string, int)[] spawns)
        {
            var r = new RoomConfig { roomName = name, elite = elite };
            foreach (var s in spawns)
                r.spawns.Add(new RoomSpawn { enemy = _enemies[s.Item1], hpOverride = s.Item2 });
            return r;
        }

        static UnlockEntry Unlock(string cardName, int cost)
        {
            return new UnlockEntry { card = _cards[cardName], cost = cost };
        }

        // ===== 美术接入 =====
        // 敌人名 -> 阵营立绘名（同阵营普通/精英/Boss 共用一张图）
        static readonly Dictionary<string, string> EnemyArt = new Dictionary<string, string>
        {
            { "焰苗小鬼", "火" }, { "熔岩守卫", "火" }, { "炽焰领主", "火" },
            { "潮汐侍从", "水" }, { "深海祭司", "水" }, { "渊潮领主", "水" },
            { "电弧游魂", "雷" }, { "雷暴巨兽", "雷" }, { "霆狱领主", "雷" },
            { "裂空羽妖", "风" }, { "飓风之眼", "风" }, { "天穹领主", "风" },
            { "碎岩守卫", "岩" }, { "山岳巨像", "岩" }, { "地脉领主", "岩" },
            { "噬影教徒", "暗" }, { "深渊骑士", "暗" }, { "终焉之主", "暗" },
        };

        static void WireArt()
        {
            // 1. 导入全部图片为 Sprite
            string enemyArtDir = "Assets/Art/Enemies";
            string worldArtDir = "Assets/Art/Enemies2";
            string frameDir = "Assets/Art/CardFrames";
            string playerArtPath = "Assets/Art/Player/元素法师.jpg";
            if (!Directory.Exists(worldArtDir)) Directory.CreateDirectory(worldArtDir);
            foreach (var f in Directory.GetFiles(enemyArtDir, "*.jpg"))
                ImportSprite(f.Replace('\\', '/'));
            foreach (var f in Directory.GetFiles(worldArtDir, "*.png"))
                ImportSprite(f.Replace('\\', '/'));
            foreach (var f in Directory.GetFiles(frameDir, "*.jpg"))
                ImportSprite(f.Replace('\\', '/'));
            ImportSprite(playerArtPath);
            AssetDatabase.Refresh();

            // 2. 绑定敌人立绘：优先六世界 PNG，旧 JPG 作为回退
            foreach (var kv in EnemyArt)
            {
                var e = AssetDatabase.LoadAssetAtPath<EnemyData>(EnemiesDir + "/" + kv.Key + ".asset");
                if (e == null) { Debug.LogWarning("缺敌人数据：" + kv.Key); continue; }
                string png = worldArtDir + "/" + kv.Value + ".png";
                string jpg = enemyArtDir + "/" + kv.Value + ".jpg";
                e.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(png);
                if (e.sprite == null)
                    e.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(jpg);
                EditorUtility.SetDirty(e);
            }

            // 3. 绑定玩家立绘 + 卡面背景（按元素枚举顺序）
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(DbPath);
            if (db != null)
            {
                db.playerPortrait = AssetDatabase.LoadAssetAtPath<Sprite>(playerArtPath);
                // 元素顺序：None=0, Fire=1, Ice=2, Poison=3, Thunder=4, Wind=5, Light=6
                string[] frameNames = { "", "火", "冰", "毒", "雷", "风", "光" };
                db.elementFrames = new List<Sprite>();
                foreach (var fn in frameNames)
                {
                    if (string.IsNullOrEmpty(fn))
                        db.elementFrames.Add(null);
                    else
                        db.elementFrames.Add(AssetDatabase.LoadAssetAtPath<Sprite>(frameDir + "/" + fn + ".jpg"));
                }
                EditorUtility.SetDirty(db);
            }
        }

        static void ImportSprite(string path)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) { Debug.LogWarning("无法导入：" + path); return; }
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            // UI 立绘会被大幅缩小显示：开启 mipmap + 三线性过滤可避免闪烁/噪点，
            // 关闭有损压缩避免块状色斑。
            imp.mipmapEnabled = true;
            imp.filterMode = FilterMode.Trilinear;
            imp.maxTextureSize = 1024;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }

        // ===== 场景 =====
        static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var gmGo = new GameObject("GameManager");
            var gm = gmGo.AddComponent<GameManager>();
            gm.database = AssetDatabase.LoadAssetAtPath<GameDatabase>(DbPath);
            gmGo.AddComponent<SfxManager>();
            gmGo.AddComponent<FxManager>();
            gmGo.AddComponent<UIManager>();

            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.08f, 0.13f);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}
