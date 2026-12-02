# 架构

一句话：`GameManager`（单例 MonoBehaviour）持有 `BattleManager`（纯逻辑）与 `UIManager`（代码搭界面），逻辑层通过事件通知表现层，界面每次状态变化就重建对象。

## 技术栈

| 项 | 值 |
| --- | --- |
| 引擎 | Unity 6000.6.7f1（`ProjectSettings/ProjectVersion.txt`） |
| 渲染 | URP 2D（`Assets/Settings/*.asset`） |
| 目标平台 | Windows x86-64 独立版 |
| 产品名 / 版本 | 元素回廊 / 0.08（`ProjectSettings/ProjectSettings.asset`） |
| 主场景 | `Assets/Scenes/Main.unity` |

## 目录职责

| 目录 | 职责 | 关键约束 |
| --- | --- | --- |
| `Scripts/Data` | ScriptableObject 与静态元数据（配色、印记常量） | 只存配置，不放流程逻辑 |
| `Scripts/Battle` | 战斗规则：`BattleManager`、`PlayerState`、`EnemyState`、`DeckManager`、`ReactionSystem`、`Rng` | 不含 MonoBehaviour，可脱离场景直接跑 |
| `Scripts/Core` | 调度中心：`GameManager` 状态推进与协程，`Rng` | 唯一能同时碰逻辑与界面的层 |
| `Scripts/UI` | 界面组件与缩放：`UIManager`、`CardView`、`EnemyView`、`PlayerView`、`Ui` | 只负责搭建与刷新，不含规则 |
| `Scripts/Systems` | 横向服务：`SettingsManager`、`SaveManager`、`SfxManager`、`FxManager` | 被任意层调用，不反向依赖 Core |
| `Scripts/Testing` | 运行时驱动（自动对局、截图、分辨率驱动） | 只在测试构建里挂载 |
| `Editor` | 数据生成、打包、自检工具 | 不进入运行时程序集 |

依赖方向：`Data ← Battle ← Core → UI`，`Systems` 横切。

## 启动链路

1. `Main.unity` 中挂有 `GameManager`，其余组件不预置。
2. `Awake()`：写 `GameManager.I`，`EnsureSystems()` 用 `GetComponent`/`AddComponent` 补齐 `SfxManager`、`FxManager`、`UIManager`。
3. `Start()` 固定顺序：`SettingsManager.Load()` → `UIManager.Build()` → 把 `shakeRoot`/`fxLayer` 交给 `FxManager` → `SaveManager.Load()` → `BindButtons()` → `UpdateAsh()` → `ShowOnly(menuScreen)`。
4. `Update()` 处理 Esc（关设置页 / 开关暂停）；`LateUpdate()` 处理「点击空白处清除选中卡与目标」。

顺序有意义：设置必须在 `Build()` 之前加载，否则首帧界面用的是未缩放的字号与未应用的分辨率。

## 界面：7 屏 + 1 覆盖层

`UIManager.Build()` 依次调用 `BuildCanvas / BuildTopbar / BuildBattle / BuildMenu / BuildPick / BuildReward / BuildShop / BuildEnd / BuildPause / BuildSettings`，全部用代码创建 GameObject。

| 成员 | 用途 |
| --- | --- |
| `menuScreen` | 主菜单（开始游戏 / 商店 / 设置） |
| `pickScreen` | 选初始元素 |
| `battleScreen` | 战斗（顶栏、敌人区、玩家位、手牌区、结束回合） |
| `rewardScreen` | 三选一卡牌奖励 |
| `shopScreen` | 复用的商店屏（Boss 前补给 / 局外商店） |
| `settingsScreen` | 设置页 |
| `endScreen` | 结算（胜/负） |
| `pauseScreen` | 覆盖层，不参与 `ShowOnly` |

`ShowOnly(x)` 关掉其余、只开一个；`ShowOverlay/HideOverlay` 只管暂停层。

改分辨率或全屏会走 `RebuildUIRoutine()`：等一帧让 `Screen.SetResolution` 生效，再 `UIManager.RebuildAll()` 按新尺寸重建，然后**必须重新 `BindButtons()`** —— 旧的按钮对象已被销毁。

## 没有集中状态机

`Phase` 枚举定义了 `Menu/Pick/Player/Enemy/Reward/Shop/Win/Lose`，但全仓**没有任何一处引用**。实际「当前状态」由三样东西共同表示：当前显示的屏幕、正在跑的协程、以及 `_busy` 标志。

新增流程时不要去找状态机，按现有做法加一屏 + 加协程即可；但要自己维护 `_busy`，否则玩家能在敌人回合里继续出牌。

## 战斗时序

玩家出牌是**即时结算**的：点击/拖拽 → `DoPlayCard` → `BattleManager.PlayCard` 同步算完 → `RefreshDynamic()`。

结束回合才走协程（`EnemyTurnRoutine`）：

```text
_busy = true
EndPlayerTurn()      每个存活敌人的印记回合数 -1
SettleMarks()        结算灼烧/中毒持续伤害，并检查二阶段
（0.4s 停顿）
for 每个存活敌人:
    EnemyAct(e)      冻结/特殊行为/普攻 + 行动后被动
    前冲动画，结束后把 position 复位为完整 Vector3
AdvanceTurn()        turn++，刷新 AP，重新抽手牌
_busy = false
```

注意敌人前冲动画必须保存**完整 `Vector3`**：转成 `Vector2` 会丢掉 z，把视图推到相机平面外，表现为「敌人攻击后消失且点不中」。

## 逻辑与表现的分界

`BattleManager` 暴露一组 C# 事件，`GameManager.SubscribeBattle()` 统一订阅并翻译成特效与音效：

| 事件 | 触发点 | 表现层动作 |
| --- | --- | --- |
| `Damage` | 卡牌对敌人造成伤害 | 命中特效、飘字、音效 |
| `MarkApplied` | 施加印记 | 印记音效 |
| `Reaction` | 联动触发 | 震屏、范围粒子、联动名飘字 |
| `EnemyEvaded` | 风系闪避成功 | 「闪避」飘字 |
| `BossPhase` | Boss 进二阶段 | 震屏 + 阶段提示 |
| `EnemyFortify` / `EnemyBuff` / `EnemyHeal` | 敌人叠甲/加攻/治疗 | 飘字 + 音效 |
| `Shield` / `Heal` | 玩家获得护盾/回复 | 音效 |
| `PlayerHit` | 玩家受击 | 震屏、玩家受击动画、飘字 |
| `PlayerDied` | 玩家生命归零 | 进结算（`_runEnded` 防重入） |
| `CardPlayed` | 出牌成功 | 施法动画 |

加新表现时订阅事件即可，不要往 `BattleManager` 里塞特效调用。

## 视图重建策略

- `RefreshBattle()`：清空容器 → `BuildEnemies` / `BuildHand` / `BuildPlayer` / `UpdateTopbar`。用于开局、换房、换世界。
- `RefreshDynamic()`：只重建手牌、刷新存活敌人、对死亡敌人调 `ShowDead()` 淡出。用于每次出牌和敌人行动后。

也就是说**对象每回合都在销毁重建**。视图组件里不要存跨回合状态（计时器、协程句柄、引用），重建后就没了。

## 数据流

```text
Assets/Editor/AutoBuild.cs   「一键构建全部」
        ↓ 生成
Assets/Data/{Cards,Enemies,GameDatabase}.asset
        ↓ 被引用
GameDatabase ──→ BattleManager（读 WorldConfig / RoomConfig / EnemyData / CardData / ReactionConfig）
```

数值放大（loop、精英、Boss）在**运行时**计算，不写回资产 —— 所以同一个敌人资产在不同世界会有不同血量，这是设计意图。

## 已知边界

- `Assets/Editor/BuildGame.cs` 的 `ReleaseRoot` 仍是开发机路径，换机器打包前必须改为本机输出目录；当前 v0.08 配置为 `F:/Unity/Release/元素回廊v0.08`。
- `AutoBuild.Card()` 有一个未使用的 `cost` 参数，真正生效的是 `cardCost`（详见 `reference/卡牌数据.md`）。
- `UIManager` 在 `Screen.width > 1700` 时把设置页整体 `localScale = 0.8`，属于高 DPI 兜底，不是布局 bug。
