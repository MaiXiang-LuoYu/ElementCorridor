// ============================================================
// GameDatabase.cs —— 全局配置（ScriptableObject），对应整个 RULES
// 右键 Create > 元素回廊 > 游戏数据库，把卡牌/敌人/房间拖入即可。
// ============================================================
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ElementCorridor
{
    /// <summary>房间内一个敌人的生成配置。</summary>
    [Serializable]
    public class RoomSpawn
    {
        public EnemyData enemy;
        public int hpOverride;   // 0 = 使用敌人默认 HP
    }

    /// <summary>一个房间的配置。</summary>
    [Serializable]
    public class RoomConfig
    {
        public string roomName;
        public bool elite;
        public List<RoomSpawn> spawns = new List<RoomSpawn>();
    }

    /// <summary>局外永久天赋。</summary>
    [Serializable]
    public class UpgradeConfig
    {
        public string key;
        public string upgradeName;
        [TextArea] public string desc;
        public int cost;
        public int max;
    }

    /// <summary>局外卡牌解锁项。</summary>
    [Serializable]
    public class UnlockEntry
    {
        public CardData card;
        public int cost;
    }

    /// <summary>Boss 前临时商店的增益。</summary>
    [Serializable]
    public class BossShopBoost
    {
        public string key;
        public string boostName;
        [TextArea] public string desc;
        public int cost;
    }

    /// <summary>一条元素联动配置。U5：从 ReactionTable 迁入数据库，便于数值调整。</summary>
    [Serializable]
    public class ReactionConfig
    {
        public ElementType mark;
        public ElementType trigger;
        public string reactionName;
        public int damage;
        public int perStack;
        public bool aoe;
        public int freeze;
        public float armorPct;
        public ElementType spread;
        public int markDmg;
        public float markDmgMult = 1f;
    }

    /// <summary>一面世界：主题、五个房间与守关 Boss。</summary>
    [Serializable]
    public class WorldConfig
    {
        public string worldName;
        public string subtitle;
        public EnemyFaction faction;
        public Color themeColor = Color.white;
        public List<RoomConfig> rooms = new List<RoomConfig>();
        public EnemyData boss;
        public int bossHp = 300;
        public int bossAttack = 22;
        public int bossDefense = 10;
        public int bossArmor = 12;
        public int bossWaveInterval = 3;
        [TextArea] public string mechanic;
    }

    [CreateAssetMenu(fileName = "GameDatabase", menuName = "元素回廊/游戏数据库", order = 0)]
    public class GameDatabase : ScriptableObject
    {
        [Header("玩家")]
        public int maxHp = 110;
        public Sprite playerPortrait;
        public int baseAp = 3;
        public int apPerTurn = 3;
        public int handSize = 5;
        public int deckCap = 30;
        public int drawCount = 5;
        public int imprintTurns = 3;
        public float healAfterRoomPct = 0.5f;

        [Header("卡牌")]
        public List<CardData> allCards = new List<CardData>();
        public List<CardData> startDeck = new List<CardData>();

        [Header("敌人")]
        public List<EnemyData> allEnemies = new List<EnemyData>();

        [Header("六面世界")]
        public List<WorldConfig> worlds = new List<WorldConfig>();

        [Header("房间（兼容旧数据；世界为空时回退）")]
        public List<RoomConfig> rooms = new List<RoomConfig>();

        [Header("元素联动（U5：配置化）")]
        public List<ReactionConfig> reactions = new List<ReactionConfig>();

        [Header("Boss（兼容旧数据；世界为空时回退）")]
        public EnemyData bossData;
        public int bossHp = 300;
        public int bossAttack = 22;
        public int bossDefense = 10;
        public int bossArmor = 12;
        public int bossWaveInterval = 3;
        public float bossMult = 1.15f;

        [Header("局外天赋")]
        public List<UpgradeConfig> shopUpgrades = new List<UpgradeConfig>();

        [Header("局外卡牌解锁")]
        public List<UnlockEntry> unlockCards = new List<UnlockEntry>();

        [Header("Boss 前临时商店")]
        public List<BossShopBoost> bossShopBoosts = new List<BossShopBoost>();

        [Header("卡面背景（按元素枚举：None/Fire/Ice/Poison/Thunder/Wind/Light）")]
        public List<Sprite> elementFrames = new List<Sprite>();

        public Sprite GetFrame(ElementType el)
        {
            int idx = (int)el;
            if (idx >= 0 && idx < elementFrames.Count) return elementFrames[idx];
            return null;
        }

        public CardData FindCard(string name)
        {
            return allCards.Find(c => c.cardName == name);
        }

        public EnemyData FindEnemy(string name)
        {
            return allEnemies.Find(e => e.enemyName == name);
        }

        public int WorldCount
        {
            get { return worlds != null ? worlds.Count : 0; }
        }

        public WorldConfig GetWorld(int index)
        {
            if (worlds == null || worlds.Count == 0) return null;
            return worlds[Mathf.Clamp(index, 0, worlds.Count - 1)];
        }
    }
}
