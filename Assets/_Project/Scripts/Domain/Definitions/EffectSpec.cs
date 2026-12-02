// ============================================================
// EffectSpec.cs -- Data-driven composable card effects
// Cards hold a List<EffectSpec> instead of hardcoded flat fields.
// ============================================================
using System;

namespace ElementCorridor.Domain
{
    [Serializable]
    public sealed class EffectSpec
    {
        public EffectKind Kind;
        public ElementType Element;
        public MarkType Mark;
        public ZoneTerrain Terrain;
        public int Amount;
        public int SecondaryAmount;
        public int Duration;
        public bool TargetAllInZone;
        public bool TargetAllEnemies;
        public bool RequireFrontZoneBonus;
        public int FrontZoneBonusAmount;
        public bool ConductionFullDamage;
        public string CardIdArg;

        public EffectSpec Clone()
        {
            return (EffectSpec)MemberwiseClone();
        }

        public static EffectSpec Damage(int amount, ElementType element, bool allInZone = false, bool allEnemies = false)
        {
            return new EffectSpec
            {
                Kind = EffectKind.Damage,
                Amount = amount,
                Element = element,
                TargetAllInZone = allInZone,
                TargetAllEnemies = allEnemies
            };
        }

        public static EffectSpec ApplyMark(MarkType mark, int stacksOrTurns, bool allInZone = false, bool allEnemies = false, bool onlyIfFrontZoneHasEnemy = false)
        {
            return new EffectSpec
            {
                Kind = EffectKind.ApplyMark,
                Mark = mark,
                Amount = stacksOrTurns,
                TargetAllInZone = allInZone,
                TargetAllEnemies = allEnemies,
                RequireFrontZoneBonus = onlyIfFrontZoneHasEnemy
            };
        }

        public static EffectSpec Detonate(ElementType triggerElement, bool fullConductionDamage = false)
        {
            return new EffectSpec
            {
                Kind = EffectKind.DetonateMarks,
                Element = triggerElement,
                ConductionFullDamage = fullConductionDamage
            };
        }

        public static EffectSpec Ward(int amount, ElementType element)
        {
            return new EffectSpec
            {
                Kind = EffectKind.GainWard,
                Amount = amount,
                Element = element
            };
        }

        public static EffectSpec Heal(int amount)
        {
            return new EffectSpec
            {
                Kind = EffectKind.HealPlayer,
                Amount = amount
            };
        }

        /// <summary>deltaZones > 0 pushes enemy right (0->2); deltaZones < 0 pulls enemy left (2->0).</summary>
        public static EffectSpec PushPull(int deltaZones)
        {
            return new EffectSpec
            {
                Kind = EffectKind.PushPull,
                Amount = deltaZones
            };
        }

        public static EffectSpec InfuseZone(ZoneTerrain terrain, int duration)
        {
            return new EffectSpec
            {
                Kind = EffectKind.InfuseZone,
                Terrain = terrain,
                Duration = duration
            };
        }

        public static EffectSpec ShiftTerrainsRight()
        {
            return new EffectSpec { Kind = EffectKind.ShiftAllTerrainsRight };
        }

        public static EffectSpec DoubleMark(MarkType mark, int frontZoneBonus = 0)
        {
            return new EffectSpec
            {
                Kind = EffectKind.DoubleMark,
                Mark = mark,
                FrontZoneBonusAmount = frontZoneBonus
            };
        }

        public static EffectSpec TriggerPoisonNow(int bonusStacksBefore = 0)
        {
            return new EffectSpec
            {
                Kind = EffectKind.TriggerPoisonNow,
                Amount = bonusStacksBefore
            };
        }

        public static EffectSpec ShredArmor(int amount, bool allEnemies = false)
        {
            return new EffectSpec
            {
                Kind = EffectKind.ShredArmor,
                Amount = amount,
                TargetAllEnemies = allEnemies
            };
        }

        public static EffectSpec GainAp(int amount)
        {
            return new EffectSpec { Kind = EffectKind.GainAp, Amount = amount };
        }

        public static EffectSpec Draw(int amount)
        {
            return new EffectSpec { Kind = EffectKind.DrawCard, Amount = amount };
        }

        public static EffectSpec RetainHandCard(int count = 1)
        {
            return new EffectSpec { Kind = EffectKind.RetainRandomHandCard, Amount = count };
        }

        public static EffectSpec DuplicateLastEcho()
        {
            return new EffectSpec { Kind = EffectKind.DuplicateLastEcho };
        }

        public static EffectSpec Cleanse()
        {
            return new EffectSpec { Kind = EffectKind.CleansePlayer };
        }

        public static EffectSpec AddCardToDiscard(string cardId, int count = 1)
        {
            return new EffectSpec
            {
                Kind = EffectKind.AddCardToDiscard,
                CardIdArg = cardId,
                Amount = count
            };
        }

        public static EffectSpec IceFireClashDraw(int drawCount)
        {
            return new EffectSpec
            {
                Kind = EffectKind.IceFireClashDraw,
                Amount = drawCount
            };
        }
    }
}
