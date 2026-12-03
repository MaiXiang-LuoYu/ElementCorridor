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
        RunEnd = 7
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
        public int SchemaVersion = 2;
        public int Ash = 0;
        public int MaxAscensionUnlocked = 0;
        public bool PrologueCompleted = false;
        public List<string> UnlockedStaffIds = new List<string> { "staff_cinder_scepter", "staff_frost_prism" };
        public List<string> CodexSeenIds = new List<string>();
        public List<string> UnlockedMemories = new List<string>();
        public int TotalRunsPlayed;
        public int TotalWins;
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
        public int AscensionLevel;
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
        public List<CorridorDoorOption> CurrentDoors = new List<CorridorDoorOption>();
        public RewardState PendingReward;
        public ShopState CurrentShop;
        public ActiveEventState CurrentEvent;
        public bool CampfireUsed;
        public string LastNotice;
    }
}
