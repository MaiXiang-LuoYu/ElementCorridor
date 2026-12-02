// ============================================================
// UnityCatalogBridge.cs -- ScriptableObject Wrappers for Unity
// Bridges Inspector-authored assets to Pure C# Domain catalog.
// ============================================================
using System.Collections.Generic;
using ElementCorridor.Domain;
using UnityEngine;

namespace ElementCorridor.Data
{
    [CreateAssetMenu(fileName = "CardDef", menuName = "ElementCorridor V2/Card Definition", order = 1)]
    public sealed class CardDefAsset : ScriptableObject
    {
        public string id;
        public string displayName;
        public ElementType element;
        public CardCategory category;
        public TargetRule targetRule;
        public int apCost = 1;
        public int coinPrice = 50;
        public bool exhaust;
        public bool innate;
        public Sprite artwork;
        [TextArea(2, 4)] public string description;
        public List<EffectSpec> effects = new List<EffectSpec>();

        public CardDefinition ToDomain()
        {
            var copy = new List<EffectSpec>();
            for (int i = 0; i < effects.Count; i++) copy.Add(effects[i].Clone());
            return new CardDefinition
            {
                Id = id,
                DisplayName = displayName,
                Element = element,
                Category = category,
                TargetRule = targetRule,
                ApCost = apCost,
                CoinPrice = coinPrice,
                Exhaust = exhaust,
                Innate = innate,
                Description = description,
                Effects = copy
            };
        }
    }

    [CreateAssetMenu(fileName = "EnemyDef", menuName = "ElementCorridor V2/Enemy Definition", order = 2)]
    public sealed class EnemyDefAsset : ScriptableObject
    {
        public string id;
        public string displayName;
        public EnemyRole role;
        public EnemyArchetype archetype;
        [Range(0, 2)] public int preferredZone;
        public int maxHp = 40;
        public int baseAttack = 10;
        public int startArmor;
        public EnemyPassiveKind passive;
        public int passiveValue;
        public Sprite cutoutSprite;

        public EnemyDefinition ToDomain()
        {
            return new EnemyDefinition
            {
                Id = id,
                DisplayName = displayName,
                Role = role,
                Archetype = archetype,
                PreferredZone = preferredZone,
                MaxHp = maxHp,
                BaseAttack = baseAttack,
                StartArmor = startArmor,
                Passive = passive,
                PassiveValue = passiveValue
            };
        }
    }
}
