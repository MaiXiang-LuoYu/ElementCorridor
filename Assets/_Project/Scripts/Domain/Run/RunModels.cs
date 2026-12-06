// ============================================================
// RunModels.cs -- Pure C# Roguelite Run Progression Models
// Covers: Branching Corridor Doors, Rewards, Relay Shop,
// Forge Campfire, Random Events, Meta Unlocks & Run History.
// ============================================================
using System.Collections.Generic;

namespace ElementCorridor.Domain
{
    public enum RunScreen
    {
        MainMenu = 0,
        CorridorMap = 1,
        Battle = 2,
        Reward = 3,
        Shop = 4,
        Campfire = 5,
        Event = 6,
        RunEnd = 7,
        LayerTransition = 8
    }

    public enum NodeKind
    {
        Battle = 0,
        Elite = 1,
        Shop = 2,
        Campfire = 3,
        Event = 4,
        Boss = 5
    }

    public sealed class CorridorDoorOption
    {
        public int DoorIndex;
        public NodeKind Kind;
        public string Title;
        public string Subtitle;
        public ZoneTerrain PreviewTerrain;
        public string EncounterId;
    }

    public sealed class ShopCardOffer
    {
        public int OfferIndex;
        public string CardId;
        public bool Upgraded;
        public int Price;
        public bool Sold;
    }

    public sealed class ShopCoreOffer
    {
        public int OfferIndex;
        public string CoreId;
        public int Price;
        public bool Sold;
    }

    public sealed class ShopState
    {
        public List<ShopCardOffer> Cards = new List<ShopCardOffer>();
        public List<ShopCoreOffer> Cores = new List<ShopCoreOffer>();
        public int RemoveCardPrice = 60;
        public bool RemovedCardHere;
        public int RefreshPrice = 40;
        public bool RefreshedHere;
    }

    public sealed class EventChoiceSpec
    {
        public int Index;
        public string Label;
        public string Hint;
        public bool Enabled = true;
    }

    public sealed class ActiveEventState
    {
        public string EventId;
        public string Title;
        public string Body;
        public List<EventChoiceSpec> Choices = new List<EventChoiceSpec>();
        public bool Resolved;
        public string OutcomeText;
    }

    public sealed class RunSnapshot
    {
        public int SchemaVersion = 1;
        public RunState Run;
        public SavedBattleState Battle;
        public uint RunRngState;
        public uint BattleRngState;
        public int NextMasterCardId;
    }

    public sealed class CoreDecisionState
    {
        public string OfferedCoreId;
        public int ReactionBonusPerAction = 10;
    }

    public sealed class RewardState
    {
        public int CoinsGained;
        public bool CoinsClaimed;
        public string CoreRewardId;
        public bool CoreClaimed;
        public List<string> CardChoices = new List<string>();
        public bool CardChosen;
        public int SkipCoinBonus = 15;
    }

    public sealed class RunMetaState
    {
        public int SchemaVersion = 3;
        public int Ash = 0;
        public bool PrologueCompleted = false;
        public List<string> UnlockedStaffIds = new List<string> { "staff_cinder_scepter", "staff_frost_prism" };
        public List<string> CodexSeenIds = new List<string>();
        public List<string> UnlockedMemories = new List<string>();
        public int TotalRunsPlayed;
        public int TotalWins;
        // 六层轮回局外进度
        public int BestLayerReached = 0;          // 历史最深通关层数 0..6
        public bool CorridorCoreObtained = false; // 旧版终局道具，兼容旧存档
        public bool RainbowGemObtained = false;   // v2.4 终局道具「彩虹宝石」，账号永久生效
        public List<string> AchievementIds = new List<string>();
        public string PendingAchievementId;
    }

    public sealed class RunState
    {
        public RunScreen Screen = RunScreen.MainMenu;
        public bool IsPrologue;
        public int PrologueStep; // 0=Push tutorial, 1=Clash tutorial, 2=Thunder/Kill, 3=Free finish
        public string EndingChosen;
        public string StaffId;
        public uint Seed;
        public SeededRng Rng;
        public int LayerIndex = 1; // 1..6 回廊深度，层数即难度等级
        public int ActIndex;      // 0..5 (Six-Faced Corridor)
        public int StepIndex;     // 0..4 per act (step 4 = Boss)
        public int Coins;
        public int PlayerHp;
        public int PlayerMaxHp;
        public int TotalTurns;
        public int EnemiesDefeated;
        public int ChemistryTriggers;
        public int EchoTriggers;
        public int CardsRemovedCount;
        public int ReactionBonusPct; // 替换/熔炼溢出核心累计的元素反应伤害加成
        public int BonusElementPct;  // 奇遇事件提供的本局元素伤害加成
        public ZoneTerrain NextBattlePresetTerrain = ZoneTerrain.Neutral;
        public bool Victory;
        public int AshEarnedThisRun;

        public List<CardInstance> MasterDeck = new List<CardInstance>();
        public List<string> OwnedCoreIds = new List<string>();
        public CoreDecisionState PendingCoreDecision;            // 持有满 6 枚时溢出核心的取舍
        public List<string> TalentIds = new List<string>();       // 跨层保留的天赋
        public List<string> PendingTalents = new List<string>();  // 层间三选一候选
        public bool LayerRestUsed = false;                        // 本层休整机会
        public bool IsLayerRest = false;                          // 当前营地是否为层间休整
        public List<CorridorDoorOption> CurrentDoors = new List<CorridorDoorOption>();
        public RewardState PendingReward;
        public ShopState CurrentShop;
        public ActiveEventState CurrentEvent;
        public bool CampfireUsed;
        public string LastNotice;

        public RunState CloneForSave()
        {
            RunState copy = (RunState)MemberwiseClone();
            copy.Rng = null; // restored from RunSnapshot.RunRngState
            return copy;
        }
    }

    // ============================================================
    // 层间天赋：每层通关后三选一，跨层永久生效
    // ============================================================
    public sealed class TalentDefinition
    {
        public string Id;
        public string Name;
        public string Desc;
        public string Kind;
        public int Value;
    }

    public static class TalentCatalog
    {
        private static readonly TalentDefinition[] ALL =
        {
            new TalentDefinition { Id = "talent_vitality", Name = "不屈血脉", Desc = "最大生命 +25，并立即回复 25 点", Kind = "MaxHp", Value = 25 },
            new TalentDefinition { Id = "talent_fortune", Name = "回廊财运", Desc = "所有战斗晶币收益 +30%", Kind = "Coin", Value = 30 },
            new TalentDefinition { Id = "talent_bulwark", Name = "先遣壁垒", Desc = "每场战斗开局获得 15 点护甲", Kind = "Armor", Value = 15 },
            new TalentDefinition { Id = "talent_insight", Name = "织廊洞察", Desc = "每回合额外抽 1 张牌", Kind = "Draw", Value = 1 },
            new TalentDefinition { Id = "talent_draftsman", Name = "构筑大师", Desc = "每进入新层时额外获得 1 张随机卡牌", Kind = "Card", Value = 1 },
            new TalentDefinition { Id = "talent_relic", Name = "遗物猎手", Desc = "每进入新层时获得 1 枚随机回廊核心", Kind = "Core", Value = 1 },
            new TalentDefinition { Id = "talent_mending", Name = "余烬疗愈", Desc = "营地与层间休整回复量 +50%", Kind = "Heal", Value = 50 },
            new TalentDefinition { Id = "talent_attunement", Name = "地脉亲和", Desc = "每场战斗开局前廊随机附着一种地脉", Kind = "Terrain", Value = 1 }
        };

        public static IList<TalentDefinition> GetAll() { return ALL; }

        public static TalentDefinition Get(string id)
        {
            for (int i = 0; i < ALL.Length; i++)
                if (ALL[i].Id == id) return ALL[i];
            return null;
        }
    }

    public sealed class AchievementDefinition
    {
        public string Id;
        public string Name;
        public string Desc;
    }

    public static class AchievementCatalog
    {
        private static readonly AchievementDefinition[] ALL =
        {
            new AchievementDefinition { Id = "ach_act1", Name = "第一道火闸的回响", Desc = "首次击败第 1 幕守关领主" },
            new AchievementDefinition { Id = "ach_act2", Name = "潮汐之后的沉默", Desc = "首次击败第 2 幕守关领主" },
            new AchievementDefinition { Id = "ach_act3", Name = "雷霆听懂了他的名字", Desc = "首次击败第 3 幕守关领主" },
            new AchievementDefinition { Id = "ach_act4", Name = "风停处", Desc = "首次击败第 4 幕守关领主" },
            new AchievementDefinition { Id = "ach_act5", Name = "山根的证词", Desc = "首次击败第 5 幕守关领主" },
            new AchievementDefinition { Id = "ach_act6", Name = "回廊的尽头", Desc = "首次通关第 6 层并见到灵" },
            new AchievementDefinition { Id = "ach_first_core", Name = "第一枚共鸣", Desc = "首次获得回廊核心" },
            new AchievementDefinition { Id = "ach_six_cores", Name = "六元加冕", Desc = "首次同时持有 6 枚回廊核心" },
            new AchievementDefinition { Id = "ach_melt", Name = "熔炉的取舍", Desc = "首次替换或熔炼溢出核心" },
            new AchievementDefinition { Id = "ach_reaction", Name = "连锁的匠人", Desc = "单局累计触发 30 次元素反应" },
            new AchievementDefinition { Id = "ach_event", Name = "廊中的选择", Desc = "首次完成一次奇遇事件" },
            new AchievementDefinition { Id = "ach_rainbow", Name = "灵的托付", Desc = "首次获得彩虹宝石" }
        };

        public static IList<AchievementDefinition> GetAll() { return ALL; }

        public static AchievementDefinition Get(string id)
        {
            for (int i = 0; i < ALL.Length; i++)
                if (ALL[i].Id == id) return ALL[i];
            return null;
        }
    }
}
