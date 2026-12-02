// ============================================================
// Enums.cs -- ElementCorridor V2 Domain Core Enums
// Zero UnityEngine dependencies.
// ============================================================
namespace ElementCorridor.Domain
{
    public enum ElementType
    {
        None = 0,
        Fire = 1,
        Ice = 2,
        Poison = 3,
        Thunder = 4,
        Wind = 5,
        Light = 6
    }

    public enum ZoneTerrain
    {
        Neutral = 0,
        Scorched = 1, // Fire: +20% fire dmg, 4 burn end-of-turn
        Wet = 2,      // Water/Melt: conducts Thunder across zone, -2 armor on hit
        Frost = 3,    // Ice: enemies -20% atk, push/pull distance +1
        Toxic = 4,    // Poison: +1 Poison on enter or end-of-turn
        Charged = 5   // Thunder: 3 shock before act, +25% chemistry dmg, chains conduction
    }

    public enum CardCategory
    {
        Attack = 0,
        Skill = 1,
        Corridor = 2,
        Power = 3,
        Curse = 4
    }

    public enum TargetRule
    {
        SelfOrNone = 0,
        SingleEnemy = 1,
        CorridorZone = 2,
        AllEnemies = 3
    }

    public enum MarkType
    {
        Burn = 0,       // Stacks unlimited; deals stacks * 3 at turn end, decays by 1
        Chill = 1,      // Minion 1 -> Freeze; Elite/Boss 2 -> Freeze + 2t FreezeImmune
        Poison = 2,     // Stacks up to 8; deals stacks * 4 at turn end, does not decay
        Shock = 3,      // Duration turns; next elemental/reaction dmg +25%
        OffBalance = 4, // Duration turns; +6 collision dmg when moved, -15% atk
        Sanctify = 5    // Duration turns; player heals 3 HP or gains 4 ward when hitting target
    }

    public enum ResonanceType
    {
        None = 0,
        PureOverdrive = 1,  // 3 identical elements
        FlowEcho = 2,       // 3 distinct elements
        HarmonicFinale = 3  // 2 sources (Fire/Ice/Poison/Light) + 1 trigger (Thunder/Wind)
    }

    public enum EnemyRole
    {
        Minion = 0,
        Elite = 1,
        Boss = 2
    }

    public enum EnemyArchetype
    {
        MeleeBruiser = 0, // Deadly in Zone 0; downgraded to Advance+LightHit in Zone 1/2
        RangedCaster = 1, // Deadly/Heals in Zone 2; interrupted & exposed in Zone 0
        Skirmisher = 2,   // Flexible mid-range attacker across zones
        Boss = 3          // Custom boss intent cycle + zone manipulation
    }

    public enum IntentKind
    {
        MeleeStrike = 0,
        RangedCast = 1,
        MultiStrike = 2,
        AdvanceStrike = 3,
        Fortify = 4,
        HealSelf = 5,
        HealAllies = 6,
        InfuseZone = 7,
        BuffAttack = 8,
        HeavyCharge = 9,
        Staggered = 10
    }

    public enum EnemyPassiveKind
    {
        None = 0,
        Ember = 1,   // After acting: +N attack (capped at base + 10)
        Tide = 2,    // After acting: if HP < 60%, heal N% max HP
        Static = 3,  // When hit by card and alive: reflect N dmg to player
        Gale = 4,    // N% chance to evade direct card hit completely
        Bulwark = 5, // After acting: +N armor (capped at maxHp / 2)
        Dread = 6    // Deal +25% dmg when player HP < 50%
    }

    public enum BattlePhase
    {
        NotStarted = 0,
        PlayerTurn = 1,
        EnemyTurn = 2,
        Victory = 3,
        Defeat = 4
    }

    public enum EffectKind
    {
        Damage = 0,
        ApplyMark = 1,
        DetonateMarks = 2,
        GainWard = 3,
        HealPlayer = 4,
        PushPull = 5,
        InfuseZone = 6,
        ShiftAllTerrainsRight = 7,
        DoubleMark = 8,
        TriggerPoisonNow = 9,
        ShredArmor = 10,
        GainAp = 11,
        DrawCard = 12,
        RetainRandomHandCard = 13,
        DuplicateLastEcho = 14,
        CleansePlayer = 15,
        AddCardToDiscard = 16,
        IceFireClashDraw = 17
    }
}
