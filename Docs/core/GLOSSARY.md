# 术语表

只解释「玩家/文档里说的词」指什么，以及它在代码里对应哪个符号。数值规则见 [DOMAIN-LOGIC.md](DOMAIN-LOGIC.md)。

## 世界与阵营

| 术语 | 含义 | 代码 |
| --- | --- | --- |
| 世界（回廊） | 一局里的一个大关卡，六个世界依次推进 | `WorldConfig` |
| 火/水/雷/风/岩/暗 | 世界的阵营。**与卡牌元素不是一套**：水、岩、暗不出现在卡牌里 | `EnemyFaction` |
| loop | 当前推进到第几个世界，从 0 起，0–5。也用作敌人数值放大系数 | `BattleManager.loop` |
| 房间 | 一个世界里的一场战斗，共 5 间，最后接 Boss | `RoomConfig` |
| 精英 | 房间标记或敌人定位；精英房全体生命 ×1.15 | `RoomConfig.elite` / `EnemyRole.Elite` |

## 元素与印记

| 术语 | 含义 | 代码 |
| --- | --- | --- |
| 元素 | 卡牌属性：火、冰、毒、雷、风、光 | `ElementType` |
| 印记源 / 引爆源 | 火冰毒负责往敌人身上盖印记；雷风负责引爆已有印记 | `CardData.mark` / `CardData.trigger` |
| 印记 | 挂在敌人身上的持续状态，3 回合后消失 | `Mark` |
| 灼烧 / 冻结 / 中毒 / 感电 / 牵引 / 护佑 | 六种印记的显示名 | `ElementMeta.GetMarkName` |
| 联动 | 印记源 + 引爆源 组合出的额外效果 | `ReactionConfig` / `ReactionSystem` |
| 过载 / 超导 / 电解 / 焚风 / 霜暴 / 瘴风 | 六种联动的名字 | `ReactionConfig.reactionName` |

## 战斗

| 术语 | 含义 | 代码 |
| --- | --- | --- |
| AP | 行动点，每回合重置，出牌消耗 | `PlayerState.ap` |
| 护盾 | 先于生命吸收伤害，回合结束不清零（本作不衰减） | `PlayerState.shield` |
| 护甲 | 敌人的减伤值，最多减掉伤害的一半 | `EnemyState.armor` |
| 意图 | 敌人这回合打算做什么：普攻/连击/治疗/蓄力/叠甲/加攻 | `IntentType` |
| 特殊行动间隔 | 每 N 回合放一次特殊行为，其余回合普攻 | `EnemyData.specialInterval` |
| 二阶段 | Boss 生命降到某个百分比时触发的一次强化 | `EnemyState.phase2` |
| 阵营被动 | 每种阵营敌人的标志性被动 | `EnemyPassive` |
| 余烬（ash） | 局外货币，跨局保存，用来买天赋与解锁 | `SaveData.ash` |

## 卡池与局外

| 术语 | 含义 | 代码 |
| --- | --- | --- |
| 卡池 | 本局拥有的全部卡牌，上限 30 | `DeckManager.deck` / `GameDatabase.deckCap` |
| 手牌 | 每回合从卡池复制并洗牌后取出的 N 张 | `DeckManager.hand` |
| 局外天赋 | 永久升级：生命/行动点/伤害/抽牌 | `UpgradeLevels` |
| 解锁 | 用余烬永久解锁卡牌，解锁后进入奖励池与商店 | `SaveData.unlockedCards` |
| Boss 前商店 | 打 Boss 之前的一次补给点，卖本局增益与卡牌 | `BossShopBoost` |
| 简介 / 详细 | 卡面文字的两种密度，不影响数值 | `CardData.desc` / `detail` |

## 工程

| 术语 | 含义 | 代码 |
| --- | --- | --- |
| 设计像素 | UI 尺寸的书写单位，按屏幕高度换算成真实像素 | `Ui.S` / `Ui.Px` |
| 一键构建 | 编辑器菜单「元素回廊/一键构建全部」，生成全部 `.asset` | `AutoBuild.BuildAll` |
