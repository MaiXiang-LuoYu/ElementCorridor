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
        public bool CorridorCoreObtained = false; // 通关第六层的终极道具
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
        public ZoneTerrain NextBattlePresetTerrain = ZoneTerrain.Neutral;
        public bool Victory;
        public int AshEarnedThisRun;

        public List<CardInstance> MasterDeck = new List<CardInstance>();
        public List<string> OwnedCoreIds = new List<string>();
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
}
