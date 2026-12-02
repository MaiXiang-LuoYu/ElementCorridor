# 元素回廊 · ElementCorridor

一款暗黑奇幻风格的单机 Roguelite 元素构筑卡牌游戏。  
在悬浮于虚空的古石长廊中醒来，以脚下的三段元素地脉为武器，推拉敌人破招、引爆化学连锁，并在提灯残响「琳」的陪伴下穿越三幕回廊，逐步揭开百年前那场封印的真相。

[下载最新试玩版](https://github.com/MaiXiang-LuoYu/ElementCorridor/releases/latest) · [游玩指南](#基本操作) · [本地构建与测试](#本地构建与测试) · [反馈问题](https://github.com/MaiXiang-LuoYu/ElementCorridor/issues)

<p align="center">
  <img src="DesktopApp/web/assets/corridor_bg.jpg" alt="元素回廊场景" width="100%" />
</p>

<p align="center">
  <img src="DesktopApp/web/assets/card_fire.jpg" alt="火元素法术" width="23.5%" />
  <img src="DesktopApp/web/assets/card_ice.jpg" alt="冰元素法术" width="23.5%" />
  <img src="DesktopApp/web/assets/card_thunder.jpg" alt="雷元素法术" width="23.5%" />
  <img src="DesktopApp/web/assets/card_wind.jpg" alt="风元素法术" width="23.5%" />
</p>

## 目录

- [游戏特色](#游戏特色)
- [法杖流派与三幕回廊](#法杖流派与三幕回廊)
- [下载与启动](#下载与启动)
- [运行环境](#运行环境)
- [基本操作](#基本操作)
- [存档与本机数据](#存档与本机数据)
- [项目架构与仓库结构](#项目架构与仓库结构)
- [本地构建与测试](#本地构建与测试)
- [常见问题](#常见问题)
- [反馈与使用说明](#反馈与使用说明)

## 游戏特色

- **活体三段走廊 × 位移破招**  
  战场分为**前廊（近战）、中廊（交锋）、终廊（施法）**三段符文石板，敌人的攻击意图与站位直接挂钩：将前排蓄力重劈的重甲守卫击退至中廊，可当场打断重击并使其意图降级；将后排远程施法者牵引至前廊，则会打断吟唱并施加破绽。
- **地脉浸染 × 四法则元素化学**  
  石板可被浸染为焦土、水洼、霜径、毒沼与雷域，与敌人身上的灼烧、寒意、蚀毒、感电等印记产生**附着、引爆、传导、相冲**四类涌现连锁。例如冰火相冲触发「骤雾」将焦土化为水洼，再以落雷沿水面导电贯穿整段走廊；精英与领主具备抗寒破冰机制，保持高策略对抗。
- **精准战术预演与单步撤回**  
  选牌悬停目标时即时推演精确伤害、必杀提示、位移落点与破招结果；在未翻开抽牌等隐藏信息前支持一键单步撤回，减少误操作成本。
- **序章实战引导与多结局记忆**  
  首次进入游戏由提灯残响「琳」带来 30 秒三步实战引导，边打边懂核心机制。三幕领主均配有进场与二阶段叙事演出，每次探索或化作余烬都会推进「回廊记忆册」碎片收集，并在通关终焉之门后由玩家亲手抉择结局。

## 法杖流派与三幕回廊

### 四把可选法杖

| 法杖 | 定位 | 初始生命 | 专属被动 | 解锁条件 |
| --- | --- | --- | --- | --- |
| **炽燃权杖** | 纯火浸染 · 焦土爆燃 | 82 | 每场战斗开始时，自动将前廊浸染为焦土（2 回合） | 默认解锁 |
| **霜雷棱镜** | 冰水铺场 · 雷电传导 | 80 | 触发「骤雾」或雷系传导时，获得 4 点护幕 | 默认解锁 |
| **瘴风提灯** | 位移推拉 · 毒沼扩散 | 78 | 每回合首次位移敌人时，对其施加 1 层蚀毒 | 40 局外余烬 |
| **圣辉星盘** | 异色回响 · 圣痕续航 | 80 | 触发「流转回响」时，额外回复 5 点生命 | 60 局外余烬 |

### 三幕挑战与难度成长

| 幕次 | 场景主题 | 守关领主 | 局内节点 |
| --- | --- | --- | --- |
| 第 1 幕 | 火之回廊 | 焚誓者 · 炽焰领主 | 常规战、地脉奇遇、精英战、回廊驿站、熔炉营地 |
| 第 2 幕 | 水雷回廊 | 失律者 · 霆狱领主 | 自由分支选门，根据起手前廊地脉规划路线 |
| 第 3 幕 | 暗影终廊 | 守望者 · 终焉之主 | 通关解锁更高**蚀刻难度（0–10）**与终章抉择 |

## 下载与启动

1. 前往 [Releases 页面](https://github.com/MaiXiang-LuoYu/ElementCorridor/releases/latest)，在 **Assets** 中下载最新 Windows 试玩包（如 `ElementCorridor-v2.1-win64.zip`）。
2. 将压缩包**完整解压**到独立文件夹。
3. 进入解压目录，双击 `ElementCorridorV2.exe` 即可开始游戏。

> 请保持 `ElementCorridorV2.exe` 与同级目录下的 DLL 文件及 `web/` 文件夹完整共存；不要只单独复制 EXE，也不要在压缩软件预览窗口中直接双击运行。

## 运行环境

| 项目 | 说明 |
| --- | --- |
| 操作系统 | Windows 10 / Windows 11（64 位） |
| 程序架构 | Windows x86-64（依赖系统内置 WebView2 Runtime） |
| 建议分辨率 | 1920 × 1080（默认窗口 1440 × 860，最低 1120 × 680） |
| 显示方式 | 独立窗口启动，支持 `F11` 无边框全屏切换 |
| 体积 | 完整解压约 **10.2 MiB** |
| 网络要求 | 纯单机离线游玩，无需联网 |

目前未测定最低 CPU、内存与显卡门槛，因此不列出未经实测的硬件配置。

## 基本操作

| 操作 | 方式 |
| --- | --- |
| 点击出牌 | 左键点击手牌选中，悬停查看精准预览后点击目标敌人或廊段 |
| 拖拽出牌 | 按住手牌直接拖至目标敌人、廊段或战场上方松手释放 |
| 取消选牌 | 右键、点击战场空白处，或按 `Esc` |
| 快捷选牌 | 数字键 `1`–`9` |
| 单步撤回 | 按 `Z` 或点击右侧「撤回」按钮 |
| 结束回合 | 按 `E` / `空格`，或点击右侧「结束回合」按钮 |
| 查看牌堆 | 按 `D`（抽牌堆）/ `A`（弃牌堆），或在顶部点击「牌组」 |
| 全屏切换 | 按 `F11` 或在设置菜单中切换 |
| 设置与暂停 | 按 `Esc` 打开菜单，支持音量调节、静音与 1.0x / 1.5x / 2.0x 演出倍速 |

## 存档与本机数据

- 局外余烬、法杖解锁、通关与局数统计、最高蚀刻难度、序章状态及「回廊记忆册」均自动保存在本机。
- 默认存档路径：`%LOCALAPPDATA%\ElementCorridorV2\meta_save.json`（写入时自动生成 `.bak` 备份文件）；当系统目录不可写时自动回退到程序同级的 `saves\meta_save.json`。
- 支持通过命令行参数 `--savedir=<路径>` 指定独立存档目录。
- 当前版本自动保存上述局外长期进度，单局战斗中途强退不会恢复至该回合；暂无云存档与跨设备同步。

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
│  └─ Tests/EditMode/          # 16 项核心规则单元测试
├─ DesktopApp/
│  ├─ Program.cs               # WinForms + WebView2 原生桌面宿主
│  ├─ lib/                     # Microsoft WebView2 x64 分发依赖
│  └─ web/                     # 前端界面、VFX 特效、Web Audio 音效、剧情与美术资源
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

构建完成后，完整可运行程序与依赖将输出至 `.\Release\`（约 10.2 MiB），直接双击 `.\Release\ElementCorridorV2.exe` 即可运行。

### 2. 运行自动化规则测试与平衡模拟

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Tools\RunVerification.ps1
```

该脚本会无头编译并执行 **16 项核心规则单元测试**，随后运行 **4 把法杖 × 300 局 = 1,200 局完整三幕蒙特卡洛模拟**，输出各法杖胜率、平均推进幕数与化学联动触发统计。

### 3. 打包发布到 GitHub Releases

`Release/`、`Tools/bin/` 与 `saves/` 均已加入 `.gitignore`，不随源码提交进 Git 历史。需要对外分发试玩包时，先运行 `BuildDesktopExe.ps1`，将 `Release/` 目录（附带 `操作说明.txt`）压缩为 ZIP，上传至 [GitHub Releases](https://github.com/MaiXiang-LuoYu/ElementCorridor/releases) 即可。

## 常见问题

### 启动时提示缺少 WebView2 Runtime 或白屏

Windows 10/11 通常自带 Microsoft Edge WebView2 Runtime。若精简系统缺失该组件，可从微软官网安装 **Evergreen WebView2 Runtime (x64)**，并确认解压目录下 `ElementCorridorV2.exe` 旁完整保留了 3 个 WebView2 DLL 与 `web/` 目录。

### Windows 提示“已保护你的电脑”

未签名独立构建首次运行可能触发 SmartScreen 拦截。确认来源为本仓库 Releases 或本地自编译产物后，点击“更多信息”即可选择继续运行。

### 推送代码时遇到网络超时或中文路径转义

- 网络异常时可为本仓库配置本地代理（仅保存在 `.git/config`，不会上传）：`git config --local http.proxy http://127.0.0.1:端口`（取消代理用 `--unset`）。
- 若 `git status` 中的中文路径显示为八进制转义，执行 `git config --local core.quotepath false` 即可正常显示中文。

## 反馈与使用说明

欢迎通过 [GitHub Issues](https://github.com/MaiXiang-LuoYu/ElementCorridor/issues) 反馈 Bug 或平衡建议，建议一并附上：

- 版本号（如 `v2.1`）或对应提交编号；
- Windows 版本、分辨率及是否稳定复现；
- 复现步骤（战斗问题建议附上结算或开局时的随机种子）；
- 预期结果、实际表现及截图/报错文本。

当前仓库未附带开源许可证；使用、修改或再分发源码、美术素材及构建产物前，请联系项目维护者确认授权范围。
