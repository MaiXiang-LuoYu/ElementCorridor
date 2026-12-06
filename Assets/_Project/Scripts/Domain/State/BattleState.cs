// ============================================================
// BattleState.cs -- Complete Deep-Cloneable Combat State
// Supports zero-drift PreviewSimulator and instant single-step Undo.
// ============================================================
using System;
using System.Collections.Generic;

namespace ElementCorridor.Domain
{
    public sealed class CardInstance
    {
        public int InstanceId;
        public string CardId;
        public bool Upgraded;
        public bool RetainedThisTurn;
        public int CostDeltaThisTurn;

        public CardInstance Clone()
        {
            return new CardInstance
            {
                InstanceId = InstanceId,
                CardId = CardId,
                Upgraded = Upgraded,
                RetainedThisTurn = RetainedThisTurn,
                CostDeltaThisTurn = CostDeltaThisTurn
            };
        }
    }

    public sealed class SavedMark
    {
        public MarkType Mark;
        public int Turns;
    }

    public sealed class SavedEnemy
    {
        public int RuntimeId;
        public string DefinitionId;
        public string DisplayName;
        public EnemyRole Role;
        public EnemyArchetype Archetype;
        public int ZoneIndex;
        public int Hp;
        public int MaxHp;
        public int Attack;
        public int BaseAttack;
        public int Armor;
        public EnemyPassiveKind Passive;
        public int PassiveValue;
        public int Phase2HpPct;
        public int Phase2AtkBonus;
        public int Phase2ArmorBonus;
        public ZoneTerrain Phase2ZoneTerrain;
        public bool Phase2Triggered;
        public int SpecialInterval;
        public int SpecialTimer;
        public IntentKind SpecialKind;
        public int SpecialValue;
        public ZoneTerrain SpecialTerrain;
        public int StunnedTurns;
        public int FreezeImmuneTurns;
        public int VulnerableTurns;
        public int AccuracyDownTurns;
        public int AtkDebuffThisTurn;
        public List<SavedMark> Marks = new List<SavedMark>();
        public EnemyIntentSpec CurrentIntent;
    }

    public sealed class SavedBattleState
    {
        public BattlePhase Phase;
        public int Turn;
        public int ActIndex;
        public int LayerIndex = 1;
        public int NextCardInstanceId = 1;
        public int NextEnemyRuntimeId = 1;
        public PlayerState Player = new PlayerState();
        public DeckPile Deck = new DeckPile();
        public List<CorridorZoneState> Zones = new List<CorridorZoneState>();
        public List<SavedEnemy> Enemies = new List<SavedEnemy>();
        public EchoQueueState Echo = new EchoQueueState();
    }

    public sealed class DeckPile
    {
        public const int MaxHandSize = 10;

        public List<CardInstance> DrawPile = new List<CardInstance>();
        public List<CardInstance> Hand = new List<CardInstance>();
        public List<CardInstance> DiscardPile = new List<CardInstance>();
        public List<CardInstance> ExhaustPile = new List<CardInstance>();

        public DeckPile Clone()
        {
            var copy = new DeckPile();
            for (int i = 0; i < DrawPile.Count; i++) copy.DrawPile.Add(DrawPile[i].Clone());
            for (int i = 0; i < Hand.Count; i++) copy.Hand.Add(Hand[i].Clone());
            for (int i = 0; i < DiscardPile.Count; i++) copy.DiscardPile.Add(DiscardPile[i].Clone());
            for (int i = 0; i < ExhaustPile.Count; i++) copy.ExhaustPile.Add(ExhaustPile[i].Clone());
            return copy;
        }

        public CardInstance FindInHand(int instanceId)
        {
            for (int i = 0; i < Hand.Count; i++)
            {
                if (Hand[i].InstanceId == instanceId) return Hand[i];
            }
            return null;
        }

        public void ShuffleDrawPile(SeededRng rng)
        {
            for (int i = DrawPile.Count - 1; i > 0; i--)
            {
                int j = rng.Range(0, i + 1);
                CardInstance tmp = DrawPile[i];
                DrawPile[i] = DrawPile[j];
                DrawPile[j] = tmp;
            }
        }

        /// <summary>Draws up to count cards; reshuffles DiscardPile into DrawPile when empty.</summary>
        public List<CardInstance> Draw(int count, SeededRng rng, out bool reshuffled)
        {
            reshuffled = false;
            var drawn = new List<CardInstance>();
            for (int i = 0; i < count; i++)
            {
                if (Hand.Count >= MaxHandSize) break;
                if (DrawPile.Count == 0)
                {
                    if (DiscardPile.Count == 0) break;
                    DrawPile.AddRange(DiscardPile);
                    DiscardPile.Clear();
                    ShuffleDrawPile(rng);
                    reshuffled = true;
                }
                int last = DrawPile.Count - 1;
                CardInstance card = DrawPile[last];
                DrawPile.RemoveAt(last);
                Hand.Add(card);
                drawn.Add(card);
            }
            return drawn;
        }
    }

    public sealed class CorridorZoneState
    {
        public const int MaxCapacity = 2;

        public int ZoneIndex;
        public ZoneTerrain Terrain;
        public int RemainingTurns;

        public CorridorZoneState() { }

        public CorridorZoneState(int index)
        {
            ZoneIndex = index;
            Terrain = ZoneTerrain.Neutral;
            RemainingTurns = 0;
        }

        public CorridorZoneState Clone()
        {
            return new CorridorZoneState(ZoneIndex)
            {
                Terrain = Terrain,
                RemainingTurns = RemainingTurns
            };
        }
    }

    public sealed class EchoQueueState
    {
        public const int Capacity = 3;

        public List<ElementType> Slots = new List<ElementType>();
        public ElementType PureOverdriveElement = ElementType.None;
        public int PureOverdriveBonusPct; // +50% for rest of turn

        public EchoQueueState Clone()
        {
            return new EchoQueueState
            {
                Slots = new List<ElementType>(Slots),
                PureOverdriveElement = PureOverdriveElement,
                PureOverdriveBonusPct = PureOverdriveBonusPct
            };
        }
    }

    public sealed class EnemyInstance
    {
        public int RuntimeId;
        public string DefinitionId;
        public string DisplayName;
        public EnemyRole Role;
        public EnemyArchetype Archetype;
        public int ZoneIndex; // 0 = Front, 1 = Mid, 2 = Far
        public int Hp;
        public int MaxHp;
        public int Attack;
        public int BaseAttack;
        public int Armor;
        public EnemyPassiveKind Passive;
        public int PassiveValue;

        public int Phase2HpPct;
        public int Phase2AtkBonus;
        public int Phase2ArmorBonus;
        public ZoneTerrain Phase2ZoneTerrain;
        public bool Phase2Triggered;

        public int SpecialInterval;
        public int SpecialTimer;
        public IntentKind SpecialKind;
        public int SpecialValue;
        public ZoneTerrain SpecialTerrain;

        public int StunnedTurns;
        public int FreezeImmuneTurns; // Boss/Elite freeze resistance!
        public int VulnerableTurns;   // +25% incoming dmg (e.g. pulled caster exposed in Zone 0)
        public int AccuracyDownTurns; // -35% outgoing dmg (from Clash Mist / 骤雾)
        public int AtkDebuffThisTurn; // From Frost Ward counter

        public Dictionary<MarkType, int> Marks = new Dictionary<MarkType, int>();
        public EnemyIntentSpec CurrentIntent;

        public bool IsAlive
        {
            get { return Hp > 0; }
        }

        public int GetMark(MarkType type)
        {
            int val;
            return Marks.TryGetValue(type, out val) ? val : 0;
        }

        public void SetMark(MarkType type, int value)
        {
            if (value <= 0) Marks.Remove(type);
            else Marks[type] = value;
        }

        public EnemyInstance Clone()
        {
            var copy = new EnemyInstance
            {
                RuntimeId = RuntimeId,
                DefinitionId = DefinitionId,
                DisplayName = DisplayName,
                Role = Role,
                Archetype = Archetype,
                ZoneIndex = ZoneIndex,
                Hp = Hp,
                MaxHp = MaxHp,
                Attack = Attack,
                BaseAttack = BaseAttack,
                Armor = Armor,
                Passive = Passive,
                PassiveValue = PassiveValue,
                Phase2HpPct = Phase2HpPct,
                Phase2AtkBonus = Phase2AtkBonus,
                Phase2ArmorBonus = Phase2ArmorBonus,
                Phase2ZoneTerrain = Phase2ZoneTerrain,
                Phase2Triggered = Phase2Triggered,
                SpecialInterval = SpecialInterval,
                SpecialTimer = SpecialTimer,
                SpecialKind = SpecialKind,
                SpecialValue = SpecialValue,
                SpecialTerrain = SpecialTerrain,
                StunnedTurns = StunnedTurns,
                FreezeImmuneTurns = FreezeImmuneTurns,
                VulnerableTurns = VulnerableTurns,
                AccuracyDownTurns = AccuracyDownTurns,
                AtkDebuffThisTurn = AtkDebuffThisTurn,
                CurrentIntent = CurrentIntent != null ? CurrentIntent.Clone() : null
            };
            foreach (var kv in Marks) copy.Marks[kv.Key] = kv.Value;
            return copy;
        }
    }

    public sealed class PlayerState
    {
        public string StaffId;
        public int Hp;
        public int MaxHp;
        public int Ap;
        public int MaxAp;
        public int WardAmount;
        public ElementType WardElement;
        public int BaseDrawPerTurn;
        public int ExtraDrawNextTurn;
        public int DrawPenaltyNextTurn;
        public float TempDamageMult;
        public bool MovedEnemyThisTurn;
        public int CorridorCardsPlayedThisTurn;
        public List<string> OwnedCoreIds = new List<string>();
        public int ReactionBonusPct;
        public int ElementBonusPct;
        public int FireBonusPct;
        public int IceBonusPct;
        public int ThunderBonusPct;
        public int CoinBonusPct;
        public int ReflectDamage;
        public bool ReflectUsed;
        public bool LowHandDraw;

        public bool HasCore(string coreId)
        {
            return OwnedCoreIds.Contains(coreId);
        }

        public PlayerState Clone()
        {
            return new PlayerState
            {
                StaffId = StaffId,
                Hp = Hp,
                MaxHp = MaxHp,
                Ap = Ap,
                MaxAp = MaxAp,
                WardAmount = WardAmount,
                WardElement = WardElement,
                BaseDrawPerTurn = BaseDrawPerTurn,
                ExtraDrawNextTurn = ExtraDrawNextTurn,
                DrawPenaltyNextTurn = DrawPenaltyNextTurn,
                TempDamageMult = TempDamageMult,
                MovedEnemyThisTurn = MovedEnemyThisTurn,
                CorridorCardsPlayedThisTurn = CorridorCardsPlayedThisTurn,
                OwnedCoreIds = new List<string>(OwnedCoreIds),
                ReactionBonusPct = ReactionBonusPct,
                ElementBonusPct = ElementBonusPct,
                FireBonusPct = FireBonusPct,
                IceBonusPct = IceBonusPct,
                ThunderBonusPct = ThunderBonusPct,
                CoinBonusPct = CoinBonusPct,
                ReflectDamage = ReflectDamage,
                ReflectUsed = ReflectUsed,
                LowHandDraw = LowHandDraw
            };
        }
    }

    public sealed class BattleState
    {
        public BattlePhase Phase = BattlePhase.NotStarted;
        public int Turn;
        public int ActIndex;
        public int LayerIndex = 1;
        public int NextCardInstanceId = 1;
        public int NextEnemyRuntimeId = 1;

        public SeededRng Rng;
        public PlayerState Player = new PlayerState();
        public DeckPile Deck = new DeckPile();
        public CorridorZoneState[] Zones = new CorridorZoneState[]
        {
            new CorridorZoneState(0),
            new CorridorZoneState(1),
            new CorridorZoneState(2)
        };
        public List<EnemyInstance> Enemies = new List<EnemyInstance>();
        public EchoQueueState Echo = new EchoQueueState();

        public SavedBattleState ToSaved()
        {
            var saved = new SavedBattleState
            {
                Phase = Phase,
                Turn = Turn,
                ActIndex = ActIndex,
                LayerIndex = LayerIndex,
                NextCardInstanceId = NextCardInstanceId,
                NextEnemyRuntimeId = NextEnemyRuntimeId,
                Player = Player,
                Deck = Deck,
                Echo = Echo
            };
            for (int i = 0; i < Zones.Length; i++) saved.Zones.Add(Zones[i]);
            for (int i = 0; i < Enemies.Count; i++)
            {
                EnemyInstance e = Enemies[i];
                var se = new SavedEnemy
                {
                    RuntimeId = e.RuntimeId,
                    DefinitionId = e.DefinitionId,
                    DisplayName = e.DisplayName,
                    Role = e.Role,
                    Archetype = e.Archetype,
                    ZoneIndex = e.ZoneIndex,
                    Hp = e.Hp,
                    MaxHp = e.MaxHp,
                    Attack = e.Attack,
                    BaseAttack = e.BaseAttack,
                    Armor = e.Armor,
                    Passive = e.Passive,
                    PassiveValue = e.PassiveValue,
                    Phase2HpPct = e.Phase2HpPct,
                    Phase2AtkBonus = e.Phase2AtkBonus,
                    Phase2ArmorBonus = e.Phase2ArmorBonus,
                    Phase2ZoneTerrain = e.Phase2ZoneTerrain,
                    Phase2Triggered = e.Phase2Triggered,
                    SpecialInterval = e.SpecialInterval,
                    SpecialTimer = e.SpecialTimer,
                    SpecialKind = e.SpecialKind,
                    SpecialValue = e.SpecialValue,
                    SpecialTerrain = e.SpecialTerrain,
                    StunnedTurns = e.StunnedTurns,
                    FreezeImmuneTurns = e.FreezeImmuneTurns,
                    VulnerableTurns = e.VulnerableTurns,
                    AccuracyDownTurns = e.AccuracyDownTurns,
                    AtkDebuffThisTurn = e.AtkDebuffThisTurn,
                    CurrentIntent = e.CurrentIntent
                };
                foreach (var kv in e.Marks) se.Marks.Add(new SavedMark { Mark = kv.Key, Turns = kv.Value });
                saved.Enemies.Add(se);
            }
            return saved;
        }

        public static BattleState FromSaved(SavedBattleState s, uint rngState)
        {
            var state = new BattleState
            {
                Phase = s.Phase,
                Turn = s.Turn,
                ActIndex = s.ActIndex,
                LayerIndex = s.LayerIndex,
                NextCardInstanceId = s.NextCardInstanceId,
                NextEnemyRuntimeId = s.NextEnemyRuntimeId,
                Rng = new SeededRng(rngState),
                Player = s.Player,
                Deck = s.Deck,
                Echo = s.Echo
            };
            if (s.Zones != null && s.Zones.Count == 3)
                state.Zones = s.Zones.ToArray();
            for (int i = 0; i < s.Enemies.Count; i++)
            {
                SavedEnemy se = s.Enemies[i];
                var e = new EnemyInstance
                {
                    RuntimeId = se.RuntimeId,
                    DefinitionId = se.DefinitionId,
                    DisplayName = se.DisplayName,
                    Role = se.Role,
                    Archetype = se.Archetype,
                    ZoneIndex = se.ZoneIndex,
                    Hp = se.Hp,
                    MaxHp = se.MaxHp,
                    Attack = se.Attack,
                    BaseAttack = se.BaseAttack,
                    Armor = se.Armor,
                    Passive = se.Passive,
                    PassiveValue = se.PassiveValue,
                    Phase2HpPct = se.Phase2HpPct,
                    Phase2AtkBonus = se.Phase2AtkBonus,
                    Phase2ArmorBonus = se.Phase2ArmorBonus,
                    Phase2ZoneTerrain = se.Phase2ZoneTerrain,
                    Phase2Triggered = se.Phase2Triggered,
                    SpecialInterval = se.SpecialInterval,
                    SpecialTimer = se.SpecialTimer,
                    SpecialKind = se.SpecialKind,
                    SpecialValue = se.SpecialValue,
                    SpecialTerrain = se.SpecialTerrain,
                    StunnedTurns = se.StunnedTurns,
                    FreezeImmuneTurns = se.FreezeImmuneTurns,
                    VulnerableTurns = se.VulnerableTurns,
                    AccuracyDownTurns = se.AccuracyDownTurns,
                    AtkDebuffThisTurn = se.AtkDebuffThisTurn,
                    CurrentIntent = se.CurrentIntent
                };
                for (int m = 0; m < se.Marks.Count; m++) e.SetMark(se.Marks[m].Mark, se.Marks[m].Turns);
                state.Enemies.Add(e);
            }
            return state;
        }

        public EnemyInstance FindEnemy(int runtimeId)
        {
            for (int i = 0; i < Enemies.Count; i++)
            {
                if (Enemies[i].RuntimeId == runtimeId) return Enemies[i];
            }
            return null;
        }

        public List<EnemyInstance> GetAliveEnemies()
        {
            var list = new List<EnemyInstance>();
            for (int i = 0; i < Enemies.Count; i++)
            {
                if (Enemies[i].IsAlive) list.Add(Enemies[i]);
            }
            return list;
        }

        public List<EnemyInstance> GetAliveEnemiesInZone(int zoneIndex)
        {
            var list = new List<EnemyInstance>();
            for (int i = 0; i < Enemies.Count; i++)
            {
                if (Enemies[i].IsAlive && Enemies[i].ZoneIndex == zoneIndex)
                    list.Add(Enemies[i]);
            }
            return list;
        }

        public bool AllEnemiesDead()
        {
            for (int i = 0; i < Enemies.Count; i++)
            {
                if (Enemies[i].IsAlive) return false;
            }
            return true;
        }

        public BattleState Clone()
        {
            var copy = new BattleState
            {
                Phase = Phase,
                Turn = Turn,
                ActIndex = ActIndex,
                LayerIndex = LayerIndex,
                NextCardInstanceId = NextCardInstanceId,
                NextEnemyRuntimeId = NextEnemyRuntimeId,
                Rng = Rng != null ? Rng.Clone() : null,
                Player = Player.Clone(),
                Deck = Deck.Clone(),
                Echo = Echo.Clone()
            };
            copy.Zones = new CorridorZoneState[3];
            for (int z = 0; z < 3; z++) copy.Zones[z] = Zones[z].Clone();
            for (int i = 0; i < Enemies.Count; i++) copy.Enemies.Add(Enemies[i].Clone());
            return copy;
        }
    }
}
