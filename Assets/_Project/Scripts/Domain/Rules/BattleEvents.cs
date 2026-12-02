// ============================================================
// BattleEvents.cs -- Immutable Commands & Event Log Stream
// Logic emits atomic events; Presentation replays with juice.
// ============================================================
using System.Collections.Generic;

namespace ElementCorridor.Domain
{
    public interface IBattleCommand { }

    public sealed class PlayCardCommand : IBattleCommand
    {
        public int CardInstanceId;
        public int TargetEnemyId;   // -1 if none
        public int TargetZoneIndex; // -1 if none (0..2 for CorridorZone cards)

        public PlayCardCommand(int cardInstanceId, int targetEnemyId = -1, int targetZoneIndex = -1)
        {
            CardInstanceId = cardInstanceId;
            TargetEnemyId = targetEnemyId;
            TargetZoneIndex = targetZoneIndex;
        }
    }

    public sealed class EndTurnCommand : IBattleCommand { }

    public interface IBattleEvent { }

    public sealed class BattleStartedEvent : IBattleEvent
    {
        public string EncounterId;
        public int Turn;
    }

    public sealed class TurnStartedEvent : IBattleEvent
    {
        public int Turn;
        public int PlayerAp;
        public int RetainedWard;
    }

    public sealed class CardDrawnEvent : IBattleEvent
    {
        public int CardInstanceId;
        public string CardId;
        public bool ReshuffledDiscard;
    }

    public sealed class CardPlayedEvent : IBattleEvent
    {
        public int CardInstanceId;
        public string CardId;
        public int ApSpent;
        public int TargetEnemyId;
        public int TargetZoneIndex;
    }

    public sealed class DamageDealtEvent : IBattleEvent
    {
        public int TargetEnemyId;
        public int RawAmount;
        public int FinalHpDamage;
        public int ArmorMitigated;
        public ElementType Element;
        public bool Evaded;
        public bool Fatal;
        public string SourceTag;
    }

    public sealed class MarkAppliedEvent : IBattleEvent
    {
        public int TargetEnemyId;
        public MarkType Mark;
        public int Delta;
        public int NewValue;
        public bool TriggeredFreeze;
        public bool BlockedByFreezeImmune;
    }

    public sealed class ChemistryTriggeredEvent : IBattleEvent
    {
        public string ReactionKey;
        public ElementType TriggerElement;
        public int PrimaryEnemyId;
        public List<int> AffectedEnemyIds = new List<int>();
        public int TotalDamage;
    }

    public sealed class ConductionEvent : IBattleEvent
    {
        public ElementType Element;
        public int SourceZoneIndex;
        public int TargetZoneIndex;
        public List<int> AffectedEnemyIds = new List<int>();
    }

    public sealed class ClashEvent : IBattleEvent
    {
        public string ClashKey; // "mist" or "miasma_blast"
        public int ZoneIndex;
        public ZoneTerrain NewTerrain;
        public int DamageDealt;
    }

    public sealed class ActorMovedEvent : IBattleEvent
    {
        public int EnemyId;
        public int FromZone;
        public int ToZone;
        public int CollisionDamage;
        public bool IntentDisrupted;
    }

    public sealed class ZoneInfusedEvent : IBattleEvent
    {
        public int ZoneIndex;
        public ZoneTerrain OldTerrain;
        public ZoneTerrain NewTerrain;
        public int Duration;
    }

    public sealed class EchoUpdatedEvent : IBattleEvent
    {
        public List<ElementType> Slots = new List<ElementType>();
    }

    public sealed class EchoResonanceEvent : IBattleEvent
    {
        public ResonanceType Type;
        public ElementType PureElement;
        public string Summary;
    }

    public sealed class WardGainedEvent : IBattleEvent
    {
        public int Amount;
        public ElementType Element;
        public int NewTotalWard;
    }

    public sealed class PlayerHealedEvent : IBattleEvent
    {
        public int Amount;
        public int ActualHealed;
        public int NewHp;
    }

    public sealed class PlayerHitEvent : IBattleEvent
    {
        public int SourceEnemyId;
        public int RawDamage;
        public int WardAbsorbed;
        public int HpLost;
        public bool Heavy;
        public bool WardBroken;
    }

    public sealed class EnemyIntentChangedEvent : IBattleEvent
    {
        public int EnemyId;
        public IntentKind NewIntentKind;
        public int ProjectedDamage;
        public string Label;
    }

    public sealed class EnemyActionEvent : IBattleEvent
    {
        public int EnemyId;
        public IntentKind Kind;
        public int Value;
        public string Label;
    }

    public sealed class BossPhaseChangedEvent : IBattleEvent
    {
        public int EnemyId;
        public int AtkBonus;
        public int ArmorBonus;
        public ZoneTerrain InfusedTerrain;
    }

    public sealed class ActorDiedEvent : IBattleEvent
    {
        public int EnemyId;
        public string DisplayName;
    }

    public sealed class BattleEndedEvent : IBattleEvent
    {
        public bool Victory;
        public int TurnsTaken;
        public int RemainingPlayerHp;
    }

    public sealed class CommandResult
    {
        public bool Success;
        public string FailureReason;
        public bool CanUndo;
        public List<IBattleEvent> Events = new List<IBattleEvent>();

        public static CommandResult Fail(string reason)
        {
            return new CommandResult { Success = false, FailureReason = reason, CanUndo = false };
        }
    }
}
