// ============================================================
// Definitions.cs -- Immutable Domain Data Definitions
// All references use stable string IDs (never display names).
// ============================================================
using System;
using System.Collections.Generic;

namespace ElementCorridor.Domain
{
    public sealed class CardDefinition
    {
        public string Id;
        public string DisplayName;
        public ElementType Element;
        public CardCategory Category;
        public TargetRule TargetRule;
        public int ApCost;
        public int CoinPrice;
        public bool Exhaust;
        public bool Innate;
        public bool Unplayable;
        public bool CurseDrawPenaltyIfHeld;
        public string Description;
        public List<EffectSpec> Effects = new List<EffectSpec>();

        // Upgraded (+) version data
        public int UpgradedApCost = -1; // -1 means same as ApCost
        public bool UpgradedExhaust;
        public bool HasUpgradedExhaustOverride;
        public string UpgradedDescription;
        public List<EffectSpec> UpgradedEffects = new List<EffectSpec>();

        public int GetCost(bool upgraded)
        {
            if (upgraded && UpgradedApCost >= 0) return UpgradedApCost;
            return ApCost;
        }

        public bool GetExhaust(bool upgraded)
        {
            if (upgraded && HasUpgradedExhaustOverride) return UpgradedExhaust;
            return Exhaust;
        }

        public List<EffectSpec> GetEffects(bool upgraded)
        {
            if (upgraded && UpgradedEffects != null && UpgradedEffects.Count > 0)
                return UpgradedEffects;
            return Effects;
        }

        public bool NeedsEnemyTarget()
        {
            return TargetRule == TargetRule.SingleEnemy;
        }

        public bool NeedsZoneTarget()
        {
            return TargetRule == TargetRule.CorridorZone;
        }
    }

    public sealed class EnemyIntentSpec
    {
        public IntentKind Kind;
        public int Damage;
        public int Hits;
        public int SecondaryValue; // armor / heal / buff amount
        public ZoneTerrain InfuseTerrain;
        public int InfuseZoneIndex; // -1 = enemy's current zone, 0..2 = explicit zone
        public int InfuseDuration;
        public string Label;

        public EnemyIntentSpec Clone()
        {
            return (EnemyIntentSpec)MemberwiseClone();
        }
    }

    public sealed class EnemyDefinition
    {
        public string Id;
        public string DisplayName;
        public EnemyRole Role;
        public EnemyArchetype Archetype;
        public int PreferredZone; // 0 = Front, 1 = Mid, 2 = Far
        public int MaxHp;
        public int BaseAttack;
        public int StartArmor;
        public EnemyPassiveKind Passive;
        public int PassiveValue;

        // Boss Phase 2
        public int Phase2HpPct;
        public int Phase2AtkBonus;
        public int Phase2ArmorBonus;
        public ZoneTerrain Phase2ZoneTerrain;

        // Special cadence
        public int SpecialInterval = 3;
        public IntentKind SpecialKind = IntentKind.HeavyCharge;
        public int SpecialValue = 160; // pct for Charge, hits for MultiStrike, amount for Heal/Fortify/Buff
        public ZoneTerrain SpecialTerrain = ZoneTerrain.Neutral;
    }

    public sealed class StaffDefinition
    {
        public string Id;
        public string DisplayName;
        public string Subtitle;
        public string PassiveDescription;
        public bool UnlockedByDefault;
        public int AshUnlockCost;
        public int StartingMaxHp = 80;
        public int StartingAp = 3;
        public int StartingDraw = 5;
        public List<string> StarterDeckCardIds = new List<string>();
    }

    public sealed class CorridorCoreDefinition
    {
        public string Id;
        public string DisplayName;
        public string Description;
        public int CoinPrice = 120;
    }

    public sealed class EnemySpawnSpec
    {
        public string EnemyId;
        public int ZoneOverride = -1; // -1 uses EnemyDefinition.PreferredZone
    }

    public sealed class EncounterDefinition
    {
        public string Id;
        public string DisplayName;
        public int ActIndex; // 0..5 (Six-Faced Corridor)
        public bool IsElite;
        public bool IsBoss;
        public ZoneTerrain[] InitialZones = new ZoneTerrain[3];
        public List<EnemySpawnSpec> Spawns = new List<EnemySpawnSpec>();
    }

    public interface IGameCatalog
    {
        CardDefinition GetCard(string id);
        EnemyDefinition GetEnemy(string id);
        StaffDefinition GetStaff(string id);
        CorridorCoreDefinition GetCore(string id);
        IList<CardDefinition> GetRewardPoolCards();
        IList<EncounterDefinition> GetEncountersForAct(int actIndex);
    }
}
