# 《元素回廊 · 失落织廊者》 (ElementCorridor V2.1)

纯单机离线 2D 暗黑奇幻元素构筑 Roguelite 卡牌游戏重构分支（`v2-rebuild`）。

> **说明**：原 `main` 分支完整保留未做修改；本分支内旧版代码已归档至 [`legacy-v1/`](legacy-v1/) 目录，便于对比审阅与通过 Pull Request 平滑升级。

## 核心玩法与特色

1. **核心卖点——三段活体走廊 × 位移破招 × 染地传导**
   - 战场由「前廊 / 中廊 / 终廊」三段可浸染地脉构成，敌人意图与所处廊段强绑定：击退前排重击手使其重劈当场破招降级、牵引后排施法者打断吟唱并附加破绽。
   - **四规则涌现化学**（附着 / 引爆 / 传导 / 相冲）：例如冰火相冲触发「骤雾」将石板化作导电「水洼」，再以雷系触发跨廊段连锁传导。
2. **30 秒交互式序章教学 & 心理学叙事主线**
   - 首次启动自动进入序章实战教学，3 步高亮引导直接掌握「位移破招 → 冰火化水洼 → 水雷传导」。
   - 随三幕守关领主与提灯残响「琳」逐步揭开百年封印真相，含双结局抉择与 7 篇可收集的「回廊记忆册」。
3. **双端复用架构（纯 C# 领域引擎）**
   - `Assets/_Project/Scripts/Domain/` 严格 `noEngineReferences: true`，零 Unity 依赖，既可作为 Unity 6（URP 2D）工程核心，也可在 Windows 10/11 上零安装依赖直接编译为原生 x64 桌面游戏（WinForms + 内嵌 Microsoft WebView2，无浏览器外壳、无微软账号登录弹窗、支持 `F11` 原生全屏）。

## 一键构建与试玩（Windows 10/11 x64，无需安装 Unity）

在仓库根目录打开 PowerShell：

```powershell
# 1. 一键编译并打包原生桌面客户端到 .\Release\ElementCorridorV2.exe
powershell -NoProfile -ExecutionPolicy Bypass -File .\Tools\BuildDesktopExe.ps1

# 2. 直接启动游戏
.\Release\ElementCorridorV2.exe
```

## 运行单元测试与 1,200 局蒙特卡洛验证

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Tools\RunVerification.ps1
```

- 覆盖 16 项核心规则单元测试（空间意图破招、Boss 抗寒防永冻、四法则化学、防尸体引爆、零偏差预览器、单步撤回与防读档、真牌库循环等）。
- 自动执行 4 把法杖 × 300 局 = 1,200 局完整三幕无头蒙特卡洛模拟。
