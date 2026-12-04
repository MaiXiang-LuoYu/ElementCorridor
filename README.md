# 元素回廊 · ElementCorridor（v2.3 · 六层轮回增强版）

《元素回廊 · 失落织廊者》是一款纯单机离线 2D 暗黑奇幻元素构筑 Roguelite 卡牌游戏。本仓库保存当前 **v2.3 增强版**全部源码、美术素材与无头验证套件，并保留 **Windows 64 位原生桌面端**一键构建脚本；原版 V1（v0.08–v0.11）工程与历史文档完整归档于 [`legacy-v1/`](legacy-v1/)。

当前版本为 **v2.3（原生 WebView2 桌面端 + 纯 C# 领域内核）**。游戏围绕**「脚下的回廊，就是你的武器」**展开——玩家通过点击或拖拽手牌在三段活体走廊中推拉敌人破招、浸染地脉并触发元素化学连锁；首次启动提供 30 秒交互式序章实战教学，随**六面世界的六位守关领主（火/水/雷/风/岩/暗）**与提灯残响「琳」逐步揭开百年封印真相。v2.3 新增**六层轮回**：层底 Boss 胜利后选天赋并深入下一层，牌组与道具跨层继承，通关第六层获得终极道具「回廊核心」；本次 v2.3 发布同时修复层间天赋界面居中、把遗物核心扩充到 7 枚，并补全层间营地的升级 / 熔毁 / 回血休整。余烬、法杖解锁、最深通关层数与「回廊记忆册」会自动保存在本机。

[下载发布包](https://github.com/MaiXiang-LuoYu/ElementCorridor/releases) · [反馈问题](https://github.com/MaiXiang-LuoYu/ElementCorridor/issues)

> 📚 **完整文档**：[元素回廊完整说明文档](Docs/元素回廊完整说明文档.md)（底层逻辑 / 玩法 / 全部内容 / 剧情） · [v2.3 更新说明](Docs/v2.3更新说明.md) · [v2.2 更新说明](Docs/v2.2更新说明.md) · [内容扩充设计案](Docs/内容扩充设计案.md)

> 本仓库采用**纯 C# 领域内核（零 Unity 依赖）+ 原生 Windows WebView2 桌面壳**双端复用架构。游玩与本地编译均**无需安装 Unity**；游戏核心 `Assets/_Project/Scripts/Domain/` 同时兼容 Unity 6（`6000.6.7f1` / URP 2D）。旧版 V1 开发者文档与原工程归档见 [`legacy-v1/Docs/README.md`](legacy-v1/Docs/README.md)。

## 目录

- [核心玩法与剧情亮点](#核心玩法与剧情亮点)
- [下载与启动](#下载与启动)
- [运行环境](#运行环境)
- [基本操作](#基本操作)
- [存档与本机数据](#存档与本机数据)
- [仓库结构](#仓库结构)
- [技术与开发说明](#技术与开发说明)
- [维护、构建与版本发布](#维护构建与版本发布)
- [常见问题](#常见问题)
- [反馈与使用说明](#反馈与使用说明)

## 核心玩法与剧情亮点

- **唯一核心卖点：三段活体走廊 × 位移破招 × 染地传导**
  - 战场由**前廊（近战）/ 中廊（交锋）/ 终廊（施法）**三段可浸染石板构成，敌人意图与所处廊段强绑定：击退前排蓄力重击手使其当场破招降级，牵引后排施法者进前廊打断吟唱并附加破绽。
  - **四法则元素化学（附着 / 引爆 / 传导 / 相冲）**：例如冰火相冲触发「骤雾」将石板化作导电「水洼」，再劈出雷系法术让闪电顺水面瞬间传导贯穿整段走廊；精英与领主自带破冰抗寒机制，杜绝无脑永冻。
- **零偏差意图预览与单步撤回**：悬停目标时由 C# 干跑模拟器实时推演精确扣血、必杀标记、位移破招与化学连锁；未翻开隐藏抽牌信息的出牌支持一键 `Z` 单步撤回。
- **30 秒交互式序章教学**：首次打开自动进入序章实战，3 步高亮引导直接上手「疾风推斥破招 → 冰火相冲化水洼 → 水雷传导清场」，随时可跳过或在主界面重温。
- **六面世界完整关卡（v2.2）**：火、水、雷、风、岩、暗六幕各有一位守关领主，共 18 场遭遇、22 种敌人；击败第 6 幕终焉之主才真正通关。
- **反转叙事与回廊记忆册**：失忆的「织廊者」在提灯残响「琳」的陪伴下穿越六幕回廊，随领主对话与局外余烬记忆逐步拼出百年封印的真相，并在终焉之门亲手决定双结局走向。
- **开发者模式（v2.2）**：设置中开启后，战斗中可一键跳过当前关卡，方便快速体验后续剧情与关卡。

## 下载与启动

### 方式一：从 GitHub Releases 下载试玩包

1. 打开 [Releases 页面](https://github.com/MaiXiang-LuoYu/ElementCorridor/releases)。
2. 选择需要的发布记录，在 **Assets** 中下载该版本的 ZIP 附件。
3. 完整解压 ZIP 到独立目录。
4. 双击目录中的 `ElementCorridorV2.exe` 直接启动。

**请完整解压后启动，并保留程序旁的所有运行依赖。** 不能只复制单个 EXE，也不要在压缩软件预览窗口中直接运行。`Microsoft.Web.WebView2.Core.dll`、`Microsoft.Web.WebView2.WinForms.dll`、`WebView2Loader.dll` 与 `web/` 目录需要随 `ElementCorridorV2.exe` 一起保留。

### 方式二：从本仓库源码一键构建（无需安装 Unity）

在仓库根目录打开 PowerShell，运行构建脚本即可在约 3 秒内编译出完整可双击运行的桌面客户端：

```powershell
# 1. 编译纯 C# 内核与原生桌面宿主，并自动打包资源到 .\Release\
powershell -NoProfile -ExecutionPolicy Bypass -File .\Tools\BuildDesktopExe.ps1

# 2. 直接启动游戏
.\Release\ElementCorridorV2.exe
```

## 运行环境

| 项目 | 当前版本（v2.2）说明 |
| --- | --- |
| 操作系统 | Windows 10 / Windows 11，64 位 |
| 程序架构 | Windows x86-64（依赖系统内置 .NET Framework 4.x 与 Edge WebView2 Runtime） |
| 建议分辨率 | 1920 × 1080（窗口默认 1440 × 860，最低支持 1120 × 680） |
| 显示方式 | 原生独立窗口启动，支持 `F11` 一键无边框全屏切换 |
| 主要输入方式 | 鼠标（点击 / 拖拽出牌），辅以快捷键 |
| Unity 编辑器 / SDK | 游玩与本地编译 `ElementCorridorV2.exe` 均**无需安装** |
| 联网与账号 | 纯单机离线，无需联网，无任何微软/外部账号登录弹窗 |
| 其他平台 | 当前构建脚本仅面向 Windows x64，未提供 macOS、Linux、Android 或纯网页版 |

完整打包后的 `Release/` 目录含全部暗黑哥特手绘卡牌插画、透明抠图角色立绘与 WebView2 运行库。目前没有经过系统测定的最低 CPU、内存、显卡或帧率指标，因此这里不列出未经验证的硬件配置。

## 基本操作

| 操作 | 使用方式 |
| --- | --- |
| 点击出牌 | 鼠标左键点击手牌选中，悬停查看精准预览后点击目标敌人或廊段出牌 |
| 拖拽出牌 | 按住手牌直接拖到目标敌人、目标廊段或战场上方松手释放 |
| 取消选牌 | 鼠标右键、点击战场空白处，或按 `Esc` 取消当前选中卡牌 |
| 快捷选牌 | 按数字键 `1`–`9` 快速选中对应手牌 |
| 单步撤回 | 按 `Z` 或点击右侧「撤回」按钮（未触发隐藏抽牌信息前可用） |
| 结束回合 | 点击右侧「结束回合」按钮，或按 `E` / `空格` |
| 查看牌堆 | 点击下方按钮或按 `D`（抽牌堆）/ `A`（弃牌堆），顶部可查看完整牌组 |
| 切换全屏 | 按 `F11` 或在设置菜单中点击「切换全屏」 |
| 设置与暂停 | 按 `Esc` 打开菜单，支持调节音效/BGM 音量、静音、演出速度（1.0x/1.5x/2.0x）与开发者模式开关 |
| 跳过关卡 | 开启开发者模式后，战斗中点击右侧「⏭ 跳过关卡」按钮 |

建议首次游玩直接体验 30 秒序章教学，熟悉位移破招与染地传导后再自由选择 4 把流派法杖或自定义种子，从第 1 层挑战到第六层。每层通关后三选一天赋，可选择直接深入下一层或回营地休整。

## 存档与本机数据

- **局外进度自动保存在本机**，包含：局外余烬、4 把法杖解锁状态、通关/游玩统计、最深通关层数、终极道具「回廊核心」、序章完成状态以及「回廊记忆册」已解锁碎片。
- 默认存档位置为 `%LOCALAPPDATA%\ElementCorridorV2\meta_save.json`（同时写入 `.bak` 原子备份防止意外断电损坏）；若系统目录不可写，会自动降级至程序同级的 `saves\meta_save.json`。
- 启动参数支持 `--savedir=<路径>` 指定独立存档目录（便于测试与便携部署）。
- 当前版本确认保存的是上述局外长期进度，**暂不承诺**进行中的单局战斗在强退后自动断点续关；暂无云存档或跨设备同步。

## 仓库结构

```text
ElementCorridor/
├─ Assets/
│  └─ _Project/
│     └─ Scripts/
│        ├─ Domain/                  # 纯 C# 游戏规则内核（noEngineReferences: true，零 Unity 依赖）
│        │  ├─ Core/                 # 枚举与确定性随机种子（SeededRng）
│        │  ├─ Definitions/          # 效果原语、法杖/卡牌/核心/敌人完整目录（MvpCatalog）
│        │  ├─ State/                # 战斗状态模型（含三段走廊、印记、回响槽、护盾）
│        │  ├─ Rules/                # 战斗引擎、空间意图、四法则化学、零偏差预览模拟器
│        │  └─ Run/                  # 局内路线/商店/营地/事件/序章/结局与局外进度状态机
│        ├─ Data/                    # Unity ScriptableObject 桥接与本地 JSON 存档服务
│        ├─ Editor/                  # Unity 编辑器校验与构建工具
│        ├─ Presentation/            # Unity 表现层程序集边界（供后续 Unity 视图扩展）
│        └─ Tests/EditMode/          # 16 项核心规则单元测试（NUnit / 无头双兼容）
├─ DesktopApp/
│  ├─ Program.cs                     # C# WinForms 原生窗口 + 内嵌 WebView2 + 本地回环 API 服务
│  ├─ lib/                           # 官方 Microsoft WebView2 x64 分发依赖 DLL
│  └─ web/                           # 前端渲染与交互层（HTML5 / CSS3 / 原生 JS / Canvas / Web Audio）
│     ├─ index.html / styles.css     # 界面布局、暗金卡框与透视发光符文走廊样式
│     ├─ app.js / story.js           # 零重建 60fps 交互状态同步、序章引导与全流程剧情剧本
│     ├─ vfx.js / audio.js           # Canvas 粒子/弹道/震屏特效与 Web Audio 合成音效
│     └─ assets/                     # 6 张 4:3 手绘卡牌插画、走廊背景与 6 张透明 Boss 立绘
├─ Docs/
│  ├─ 元素回廊完整说明文档.md        # 底层逻辑 / 玩法 / 全部内容 / 剧情（v2.2 完整说明）
│  ├─ v2.2更新说明.md                # 本次版本更新内容
│  └─ 内容扩充设计案.md              # v2.1 时期产出的扩充规划（供对照）
├─ Tools/
│  ├─ BuildDesktopExe.ps1            # Windows x64 一键编译与打包脚本（输出到 Release/）
│  ├─ RunVerification.ps1            # 无头一键验证脚本（16 项单测 + 1,200 局蒙特卡洛模拟）
│  └─ HeadlessVerification.cs        # 命令行无头测试与蒙特卡洛平衡模拟入口
├─ Packages/ & ProjectSettings/      # Unity 6 工程最小配置清单
├─ legacy-v1/                        # 原版 V1（v0.08–v0.11）完整工程、文档与发布脚本归档
├─ .gitattributes / .gitignore       # 换行规范与构建产物忽略规则（忽略 Release/、Tools/bin/、saves/）
└─ README.md
```

## 技术与开发说明

本版本采用**「纯 C# 核心逻辑 + 原生桌面容器 + WebView 渲染界面」**的分层架构（思路类似 Tauri / 原生内核驱动的 WebView 桌面应用，但直接由 Windows 自带的 `.NET Framework` 编译器构建，零外部运行时安装负担）：

1. **核心游戏引擎（C#，无任何浏览器或 Unity 依赖）**
   - 位于 `Assets/_Project/Scripts/Domain/`，所有战斗结算、伤害公式、空间位移破招、四法则化学、Boss 二阶段、真牌库循环、干跑预览、单步撤回与局外存档均在 C# 领域层完成。
   - 全部 C# 源码刻意保持与 `.NET Framework 4.x` `csc.exe` 及 Unity 6 双向兼容，严格以 `/warn:4 /warnaserror` 编译。
2. **原生 Windows 桌面宿主（C# WinForms + Microsoft Edge WebView2）**
   - `DesktopApp/Program.cs` 将纯 C# 领域引擎与本地 `127.0.0.1` 轻量 HTTP/JSON 服务端直接编译进单个 64 位原生 `ElementCorridorV2.exe`，并在原生窗口中嵌入官方 WebView2 控件渲染画面，禁用浏览器右键/缩放/快捷键，彻底避免调用外部浏览器触发账号登录弹窗。
3. **前端渲染与交互表现层（HTML5 / CSS3 / 原生 JavaScript / Canvas / SVG / Web Audio）**
   - `DesktopApp/web/` 仅负责视图渲染、手绘卡面展示、贝塞尔瞄准箭、Canvas 粒子弹道特效、合成音效与剧情对话框，**不参与任何规则判定**；鼠标悬停预览直接调用 C# `PreviewSimulator` 并在原地更新覆层，保证 60fps 流畅手感。
4. **自动化质量校验（无需 Unity 即可运行）**
   - 运行下方命令可编译并执行 **16 项领域单元测试**与 **4 把法杖 × 300 局 = 1,200 局完整六幕蒙特卡洛模拟**：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Tools\RunVerification.ps1
```

当前基准数据：

| 法杖 | 胜率 | 平均推进幕数 | 平均回合 |
| --- | --- | --- | --- |
| 炽燃权杖 | 33.7% | 3.91 | 74.1 |
| 霜雷棱镜 | 7.0% | 2.89 | 76.5 |
| 瘴风提灯 | 49.0% | 4.63 | 68.3 |
| 圣辉星盘 | 20.7% | 3.26 | 140.4 |

- 覆盖 16 项核心规则单元测试（空间意图破招、Boss 抗寒防永冻、四法则化学、防尸体引爆、零偏差预览器、单步撤回与防读档、真牌库循环等）。
- 自动执行 4 把法杖 × 300 局 = 1,200 局完整六幕无头蒙特卡洛模拟。

## 维护、构建与版本发布

### 准备工作

- 安装 Git for Windows，并确保终端可运行 `git --version`。
- 确认当前仓库已配置提交者身份（Git 提交身份与 GitHub 登录认证是两套独立设置）：

```powershell
git config user.name "你的名字"
git config user.email "你的提交邮箱"
```

### 推荐开发与提交步骤

1. 修改 `Assets/_Project/Scripts/Domain/` 或 `DesktopApp/` 源码。
2. 运行规则单测与蒙特卡洛模拟，确认 16/16 通过、0 死锁 0 崩溃：
   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\Tools\RunVerification.ps1
   ```
3. 运行桌面端编译脚本，确认 0 警告编译并通过本地双击试玩验证：
   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\Tools\BuildDesktopExe.ps1
   ```
4. 检查变更并提交推送（`Release/`、`Tools/bin/`、`saves/` 已被 `.gitignore` 自动忽略，不要把二进制构建产物提交进 Git 历史）：
   ```powershell
   git status --short
   git add --all
   git commit -m "填写本次改动"
   git push -u origin v2-rebuild
   ```

> ⚠️ **改完 C# 源码必须重新运行 `BuildDesktopExe.ps1` 编译 exe**，否则用户运行的仍是旧规则。前端 js/css 改动也需同步到 `Release/web/`（构建脚本会自动复制）。

### 打包分发到 GitHub Releases

仓库源码推送与 Releases 试玩包分发保持独立：

1. 先运行 `.\Tools\BuildDesktopExe.ps1` 生成最新 `Release/` 目录。
2. 将 `Release/` 目录压缩为独立 ZIP（例如 `ElementCorridor-v2.2-win64.zip`，压缩包内应包含 `ElementCorridorV2.exe`、3 个 WebView2 DLL 与完整 `web/` 目录）。
3. 在 GitHub 仓库的 [Releases 页面](https://github.com/MaiXiang-LuoYu/ElementCorridor/releases) 新建版本并上传该 ZIP 附件（原版自动化发布脚本保留在 `legacy-v1/publish-release.ps1` 供参考）。

## 常见问题

### 启动提示缺少 WebView2 Runtime 或无法打开画面

Windows 10/11 通常已预装 Microsoft Edge WebView2 Runtime。若精简版系统缺失该组件，请从微软官方安装 **Evergreen WebView2 Runtime (x64)**，并确认 `ElementCorridorV2.exe` 同级目录下完整保留了 `Microsoft.Web.WebView2.Core.dll`、`Microsoft.Web.WebView2.WinForms.dll`、`WebView2Loader.dll` 与 `web/` 文件夹。

### Windows 提示"已保护你的电脑"

未签名独立构建在首次运行时可能触发 Windows SmartScreen 提示。确认来源为本仓库发布页或本地自编译产物后，可点击"更多信息"决定是否继续运行。

### 推送报 `Connection was reset`、TLS 错误或连接超时

属于本机网络或代理问题，不代表本地提交丢失。按需查看或配置当前仓库代理（仅保存在本机 `.git/config`，不会上传）：

```powershell
git config --local --get http.proxy
git config --local http.proxy http://127.0.0.1:你的代理端口
# 恢复直连时：
git config --local --unset http.proxy
```

### Git 日志里的中文文件名显示成 `\345\205…`

这是 Git 对非 ASCII 路径的默认转义显示，执行以下命令即可在当前仓库直接显示中文：

```powershell
git config --local core.quotepath false
```

### 为什么不把 `Release/` 直接提交进 Git？

频繁提交可执行文件与重复打包资源会使 Git 历史体积持续膨胀，且删除旧文件无法缩小历史体积。源码、美术原图与 WebView2 分发库均已保存在 `DesktopApp/` 中，任何人拉取代码后执行 `.\Tools\BuildDesktopExe.ps1` 即可 3 秒重建 `Release/`；面向普通玩家的免编译压缩包统一通过 GitHub Releases 分发。

## 反馈与使用说明

请通过 [GitHub Issues](https://github.com/MaiXiang-LuoYu/ElementCorridor/issues) 反馈问题，并尽量附上：

- 版本号（如 `v2.2`）或对应 Release / 提交编号。
- Windows 版本、屏幕分辨率，以及问题是否稳定复现。
- 从启动游戏到问题发生的复现步骤（如在战斗中触发，建议一并附上该局的随机种子）。
- 预期结果与实际结果。
- 截图、报错文本；涉及进度异常时说明余烬、记忆册或法杖解锁的变化。

当前仓库未提供许可证文件；使用、修改或再分发代码、素材及构建产物前，请联系项目维护者确认授权范围。
