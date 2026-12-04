# 元素回廊 · ElementCorridor（v2.3 · 六层轮回增强版）

一款暗黑奇幻风格的单机 Roguelite 元素构筑卡牌游戏。  
在悬浮于虚空的古石长廊中醒来，以脚下的三段元素地脉为武器，推拉敌人破招、引爆化学连锁，并在提灯残响「琳」的陪伴下穿越六层回廊，逐步揭开百年前那场封印的真相。

[下载最新试玩版](https://github.com/MaiXiang-LuoYu/ElementCorridor/releases/latest) · [游玩指南](#基本操作) · [完整文档](Docs/元素回廊完整说明文档.md) · [反馈问题](https://github.com/MaiXiang-LuoYu/ElementCorridor/issues)

<p align="center">
  <img src="DesktopApp/web/assets/corridor_bg.jpg" alt="元素回廊场景" width="100%" />
</p>

<p align="center">
  <img src="DesktopApp/web/assets/card_fire.jpg" alt="火元素法术" width="23.5%" />
  <img src="DesktopApp/web/assets/card_ice.jpg" alt="冰元素法术" width="23.5%" />
  <img src="DesktopApp/web/assets/card_thunder.jpg" alt="雷元素法术" width="23.5%" />
  <img src="DesktopApp/web/assets/card_wind.jpg" alt="风元素法术" width="23.5%" />
</p>

> 📚 **完整文档**：[元素回廊完整说明文档](Docs/元素回廊完整说明文档.md)（底层逻辑 / 玩法 / 全部内容 / 剧情） · [v2.3 更新说明](Docs/v2.3更新说明.md) · [v2.2 更新说明](Docs/v2.2更新说明.md) · [内容扩充设计案](Docs/内容扩充设计案.md)

> 本仓库采用**纯 C# 领域内核（零 Unity 依赖）+ 原生 Windows WebView2 桌面壳**双端复用架构。游玩与本地编译均**无需安装 Unity**；游戏核心 `Assets/_Project/Scripts/Domain/` 同时兼容 Unity 6（`6000.6.7f1` / URP 2D）。旧版 V1 开发者文档与原工程归档见 [`legacy-v1/Docs/README.md`](legacy-v1/Docs/README.md)。

## 目录

- [游戏特色](#游戏特色)
- [六层轮回与法杖流派](#六层轮回与法杖流派)
- [下载与启动](#下载与启动)
- [运行环境](#运行环境)
- [基本操作](#基本操作)
- [存档与本机数据](#存档与本机数据)
- [项目架构与仓库结构](#项目架构与仓库结构)
- [本地构建与测试](#本地构建与测试)
- [维护、构建与版本发布](#维护构建与版本发布)
- [常见问题](#常见问题)
- [反馈与使用说明](#反馈与使用说明)

## 游戏特色

- **活体三段走廊 × 位移破招**  
  战场分为**前廊（近战）、中廊（交锋）、终廊（施法）**三段符文石板，敌人的攻击意图与站位直接挂钩：将前排蓄力重劈的重甲守卫击退至中廊，可当场打断重击并使其意图降级；将后排远程施法者牵引至前廊，则会打断吟唱并施加破绽。
- **地脉浸染 × 四法则元素化学**  
  石板可被浸染为焦土、水洼、霜径、毒沼与雷域，与敌人身上的灼烧、寒意、蚀毒、感电等印记产生**附着、引爆、传导、相冲**四类涌现连锁。例如冰火相冲触发「骤雾」将焦土化为水洼，再以落雷沿水面导电贯穿整段走廊；精英与领主具备抗寒破冰机制，保持高策略对抗。
- **精准战术预演与单步撤回**  
  选牌悬停目标时由 C# 干跑模拟器实时推演精确扣血、必杀提示、位移落点与化学连锁；在未翻开抽牌等隐藏信息前支持一键 `Z` 单步撤回。
- **序章实战引导与反转叙事**  
  首次进入游戏由提灯残响「琳」带来 30 秒三步实战引导，边打边懂核心机制。六位守关领主各有进场与二阶段叙事演出，每次探索或化作余烬都会推进「回廊记忆册」碎片收集，并在终焉之门后由玩家亲手抉择结局。
- **六层轮回 × 跨层成长（v2.3）**  
  一层即完整六幕六 Boss。击败层底领主后三选一天赋，并选择「深入下一层」或「回营地休整」；牌组、遗物核心、晶币与天赋跨层继承。通关第六层获得独立终极道具「回廊核心」。
- **开发者模式（v2.2）**  
  设置中开启后，战斗中可一键跳过当前关卡，方便快速体验后续剧情与关卡。

## 六层轮回与法杖流派

v2.3 已**取消蚀刻难度**，层数即难度等级（上限 6）。每层敌人生命 +10%、攻击 +6%，敌人数量随层递增；深层领主大招间隔缩短、威力与开局护甲提升，并在第 4 层起补足被动。

### 四把可选法杖

| 法杖 | 定位 | 初始生命 | 专属被动 | 解锁条件 |
| --- | --- | --- | --- | --- |
| **炽燃权杖** | 纯火浸染 · 焦土爆燃 | 82 | 每场战斗开始时，自动将前廊浸染为焦土（2 回合） | 默认解锁 |
| **霜雷棱镜** | 冰水铺场 · 雷电传导 | 80 | 触发「骤雾」或雷系传导时，获得 4 点护幕 | 默认解锁 |
| **瘴风提灯** | 位移推拉 · 毒沼扩散 | 78 | 每回合首次位移敌人时，对其施加 1 层蚀毒 | 40 局外余烬 |
| **圣辉星盘** | 异色回响 · 圣痕续航 | 80 | 触发「流转回响」时，额外回复 5 点生命 | 60 局外余烬 |

### 六层挑战与天赋

| 维度 | 规则 |
| --- | --- |
| 一层结构 | 完整 6 幕 6 Boss（火 / 水 / 雷 / 风 / 岩 / 暗） |
| 层底奖励 | 三选一天赋，随后选择「深入下一层」或「回营地休整」 |
| 跨层继承 | 牌组、遗物核心、晶币、天赋全部保留；幕进度重置为第 1 幕 |
| 层间休整 | 回血 / 升级卡牌 / 熔毁卡牌三选一，每层限一次 |
| 通关奖励 | 第 6 层通关获得独立终极道具「回廊核心」并进入双结局 |
| 战败处理 | 任意层战败回主菜单，局外余烬、记忆册与法杖解锁保留 |

## 下载与启动

1. 打开 [Releases 页面](https://github.com/MaiXiang-LuoYu/ElementCorridor/releases/latest)，下载 `ElementCorridor-v2.3-win64.zip`。
2. 将压缩包**完整解压**到独立文件夹。
3. 进入解压目录，运行 `Game/ElementCorridorV2.exe`（若从源码脚本自行构建，则运行 `Release/ElementCorridorV2.exe`）。

> 请保持 `ElementCorridorV2.exe` 与同级目录下的 DLL 文件及 `web/` 文件夹完整共存；不要只单独复制 EXE，也不要在压缩软件预览窗口中直接双击运行。

## 运行环境

| 项目 | 当前版本（v2.3）说明 |
| --- | --- |
| 操作系统 | Windows 10 / Windows 11（64 位） |
| 程序架构 | Windows x86-64（依赖系统内置 WebView2 Runtime） |
| 建议分辨率 | 1920 × 1080（默认窗口 1440 × 860，最低 1120 × 680） |
| 显示方式 | 独立窗口启动，支持 `F11` 无边框全屏切换 |
| 体积 | GitHub 发布包约 33.9 MB（含源码与可运行程序） |
| 网络要求 | 纯单机离线游玩，无需联网与账号登录 |
| Unity 编辑器 | 游玩与本地编译桌面端均**无需安装** |
| 其他平台 | 当前构建脚本仅面向 Windows x64，未提供 macOS / Linux / 网页版 |

完整打包后的 `Release/` 目录含全部暗黑哥特手绘卡牌插画、透明抠图角色立绘与 WebView2 运行库。目前没有经过系统测定的最低 CPU、内存、显卡或帧率指标，因此不列出未经验证的硬件配置。

## 基本操作

| 操作 | 方式 |
| --- | --- |
| 点击出牌 | 左键点击手牌选中，悬停查看精准预览后点击目标敌人或廊段 |
| 拖拽出牌 | 按住手牌直接拖至目标敌人、廊段或战场上方松手释放 |
| 取消选牌 | 右键、点击战场空白处，或按 `Esc` |
| 快捷选牌 | 数字键 `1`–`9` |
| 单步撤回 | 按 `Z` 或点击右侧「撤回」按钮（未触发隐藏抽牌信息前可用） |
| 结束回合 | 按 `E` / `空格`，或点击右侧「结束回合」按钮 |
| 查看牌堆 | 按 `D`（抽牌堆）/ `A`（弃牌堆），或在顶部查看完整牌组 |
| 全屏切换 | 按 `F11` 或在设置菜单中切换 |
| 设置与暂停 | 按 `Esc` 打开菜单，支持音量调节、静音、演出倍速与开发者模式开关 |
| 跳过关卡 | 开启开发者模式后，战斗中点击右侧「⏭ 跳过关卡」按钮 |

建议首次游玩直接体验 30 秒序章教学，熟悉位移破招与染地传导后再自由选择四把流派法杖，从第 1 层挑战到第六层。每层通关后三选一天赋，可选择直接深入下一层或回营地休整。

## 存档与本机数据

- 局外余烬、法杖解锁、通关与游玩统计、最深通关层数、终极道具「回廊核心」、序章状态及「回廊记忆册」均自动保存在本机。
- 默认存档路径：`%LOCALAPPDATA%\ElementCorridorV2\meta_save.json`（写入时自动生成 `.bak` 备份文件）；当系统目录不可写时自动回退到程序同级的 `saves\meta_save.json`。
- 支持通过命令行参数 `--savedir=<路径>` 指定独立存档目录（便于测试与便携部署）。
- 当前版本保存的是上述局外长期进度，**暂不承诺**进行中的单局战斗在强退后自动断点续关；暂无云存档与跨设备同步。

## 项目架构与仓库结构

项目采用**核心逻辑与表现层彻底解耦**的三层架构：

- **核心领域引擎（纯 C#）**：`Assets/_Project/Scripts/Domain/` 实现全部战斗结算、空间意图、四法则元素化学、零偏差干跑预览器、单步撤回与局内/局外流程。零外部引擎依赖，既可供桌面宿主直接编译，也兼容 Unity 6（`6000.6.7f1`）工程结构。
- **原生桌面宿主（C# WinForms + Microsoft WebView2）**：`DesktopApp/Program.cs` 将核心引擎与本地回环通信服务编译为 64 位原生 `ElementCorridorV2.exe`，通过内嵌 WebView2 呈现游戏窗口与原生全屏控制。
- **前端表现层（HTML5 / CSS3 / JavaScript / Canvas / Web Audio）**：`DesktopApp/web/` 负责手绘牌面渲染、透视走廊视觉、粒子与弹道特效、合成音效与剧情演出，本身不承担规则计算。

```text
ElementCorridor/
├─ Assets/_Project/Scripts/
│  ├─ Domain/                  # 纯 C# 核心规则引擎（战斗、化学、空间意图、预览、局内流程）
│  ├─ Data/                    # 数据桥接与本地 JSON 持久化
│  ├─ Editor/                  # 编辑器数据校验与构建脚本
│  ├─ Presentation/            # 表现层程序集边界
│  └─ Tests/EditMode/          # 领域规则单元测试
├─ DesktopApp/
│  ├─ Program.cs               # WinForms + WebView2 原生桌面宿主与本地 API
│  ├─ lib/                     # Microsoft WebView2 x64 分发依赖
│  └─ web/                     # 前端界面、VFX、Web Audio、剧情与美术资源
├─ Docs/
│  ├─ 元素回廊完整说明文档.md  # 底层逻辑 / 玩法 / 全部内容 / 剧情
│  ├─ v2.3更新说明.md          # 六层轮回与最终增强说明
│  ├─ v2.2更新说明.md
│  └─ 内容扩充设计案.md
├─ Tools/
│  ├─ BuildDesktopExe.ps1      # Windows x64 一键编译与打包脚本（输出至 Release/）
│  ├─ RunVerification.ps1      # 无头单元测试与 1,200 局蒙特卡洛平衡模拟脚本
│  └─ HeadlessVerification.cs  # 自动化测试与蒙特卡洛验证入口
├─ Packages/ & ProjectSettings/
├─ legacy-v1/                  # 早期 v0.08–v0.11 Unity 原型与历史开发者文档归档
└─ README.md
```

## 本地构建与测试

### 1. 编译打包 Windows 客户端

在仓库根目录打开 PowerShell 运行：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Tools\BuildDesktopExe.ps1
```

构建完成后，可运行程序与依赖输出至 `.\Release\`，直接双击 `.\Release\ElementCorridorV2.exe` 即可运行。

> ⚠️ **改完 C# 源码必须重新运行 `BuildDesktopExe.ps1` 编译 exe**，否则用户运行的仍是旧规则。前端 js/css 改动也需同步到 `Release/web/`（构建脚本会自动复制）。

### 2. 运行自动化规则测试与平衡模拟

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Tools\RunVerification.ps1
```

该脚本会无头编译并执行 16 项领域单元测试、六层轮回验证、真实击杀层底 Boss 进入层间结算回归、7 核心 / 熔毁卡牌验证，随后运行 4 把法杖 × 300 局 = 1,200 局完整六幕蒙特卡洛模拟。当前基准数据详见 [`Docs/v2.3更新说明.md`](Docs/v2.3更新说明.md)。

## 维护、构建与版本发布

1. 修改 `Assets/_Project/Scripts/Domain/` 或 `DesktopApp/` 源码。
2. 运行规则单测与蒙特卡洛模拟，确认测试通过、0 死锁 0 崩溃。
3. 运行桌面端编译脚本，确认编译通过并本地双击试玩验证。
4. 检查变更并提交推送（`Release/`、`Tools/bin/`、`saves/` 已被 `.gitignore` 自动忽略，不要把二进制构建产物提交进 Git 历史）：

```powershell
git status --short
git add --all
git commit -m "填写本次改动"
git push -u origin <分支名>
```

### 打包分发到 GitHub Releases

仓库源码推送与 Releases 试玩包分发保持独立：

1. 先运行 `.\Tools\BuildDesktopExe.ps1` 生成最新 `Release/` 目录。
2. 将最新源码与可运行程序打包为 `ElementCorridor-v2.3-win64.zip`（压缩包内应包含 `Source/` 与 `Game/`，其中 `Game/` 含 `ElementCorridorV2.exe`、3 个 WebView2 DLL 与完整 `web/` 目录）。
3. 在 GitHub 仓库的 [Releases 页面](https://github.com/MaiXiang-LuoYu/ElementCorridor/releases) 新建或更新版本并上传该 ZIP 附件。

## 常见问题

### 启动时提示缺少 WebView2 Runtime 或白屏

Windows 10/11 通常自带 Microsoft Edge WebView2 Runtime。若精简系统缺失该组件，可从微软官网安装 **Evergreen WebView2 Runtime (x64)**，并确认解压目录下 `ElementCorridorV2.exe` 旁完整保留了 3 个 WebView2 DLL 与 `web/` 目录。

### Windows 提示「已保护你的电脑」

未签名独立构建在首次运行时可能触发 Windows SmartScreen 提示。确认来源为本仓库发布页或本地自编译产物后，可点击“更多信息”决定是否继续运行。

### 打完关底 Boss 却没有进入下一层

只有**击败**第 6 幕守关领主（终焉之主）才会触发天赋选择与下一层入口。若结算页显示「余烬重燃」且生命为 0，说明本局是在 Boss 战中战败；战败页会明确提示「未通过关底领主」。反伤/自伤与敌人同归于尽的情况已按胜利判定处理。

### 推送代码时遇到网络超时或中文路径转义

- 网络异常时可为本仓库配置本地代理（仅保存在 `.git/config`，不会上传）：`git config --local http.proxy http://127.0.0.1:端口`（取消代理用 `--unset`）。
- 若 `git status` 中的中文路径显示为八进制转义，执行 `git config --local core.quotepath false` 即可正常显示中文。

## 反馈与使用说明

欢迎通过 [GitHub Issues](https://github.com/MaiXiang-LuoYu/ElementCorridor/issues) 反馈 Bug 或平衡建议，建议一并附上：

- 版本号（如 `v2.3`）或对应 Release / 提交编号。
- Windows 版本、屏幕分辨率，以及问题是否稳定复现。
- 从启动游戏到问题发生的复现步骤（如在战斗中触发，建议一并附上该局的随机种子）。
- 预期结果与实际结果。
- 截图、报错文本；涉及进度异常时说明余烬、记忆册或法杖解锁的变化。

当前仓库未附带开源许可证；使用、修改或再分发源码、美术素材及构建产物前，请联系项目维护者确认授权范围。
