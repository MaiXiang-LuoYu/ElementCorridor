# 元素回廊 · ElementCorridor

元素回廊是一款围绕元素与卡牌构筑展开的回合制游戏。本仓库用于保存和分发 **Windows 64 位试玩版**，并通过 GitHub Actions 在每次推送后自动生成可下载的 ZIP。

当前版本目录为 **v0.03**。玩家可以通过点击或拖拽手牌对敌人出牌，在战斗中管理回合，并使用卡池背包查看卡牌；余烬与商店解锁会自动保存在本机。

[下载发布包](https://github.com/MaiXiang-LuoYu/ElementCorridor/releases) · [查看打包进度](https://github.com/MaiXiang-LuoYu/ElementCorridor/actions) · [反馈问题](https://github.com/MaiXiang-LuoYu/ElementCorridor/issues)

> 本仓库当前存放的是 Unity 构建成品及发布脚本，没有包含完整 Unity 工程。下载试玩无需安装 Unity；修改游戏逻辑、场景或素材需要另行使用原始工程重新构建。

## 目录

- [下载与启动](#下载与启动)
- [运行环境](#运行环境)
- [基本操作](#基本操作)
- [存档与本机数据](#存档与本机数据)
- [仓库结构](#仓库结构)
- [技术与开发说明](#技术与开发说明)
- [维护与上传新版本](#维护与上传新版本)
- [自动打包与发布](#自动打包与发布)
- [常见问题](#常见问题)
- [反馈与使用说明](#反馈与使用说明)

## 下载与启动

### 从 GitHub Releases 下载

1. 打开 [Releases 页面](https://github.com/MaiXiang-LuoYu/ElementCorridor/releases)。
2. 选择需要的发布记录，在 **Assets** 中下载 `ElementCorridor.zip`。
3. 完整解压 ZIP，进入 `ElementCorridor` 目录，再进入其中的试玩版目录。
4. 双击 `ElementCorridor.exe` 启动。

当前本地试玩目录名为 `元素回廊v0.03`；早期提交及其发布包使用过 `元素回廊_试玩版`，应以实际下载的版本为准。

### 使用仓库内的版本包

仓库根目录也保留了 [元素回廊v0.03.zip](<元素回廊v0.03.zip>)。将它解压到一个独立文件夹后，直接运行解压目录中的 `ElementCorridor.exe`。此版本包的程序文件直接位于 ZIP 根层级，与自动发布包外层的目录结构不同。

本地已有解压文件时，可以直接进入 `元素回廊v0.03` 目录运行。

**请完整解压后启动，并保留程序旁的所有运行依赖。** 不能只复制 EXE，也不要在压缩软件的预览窗口中直接运行。`UnityPlayer.dll`、`ElementCorridor_Data` 与 `MonoBleedingEdge` 等文件需要随程序一起保留。

## 运行环境

| 项目 | 当前版本说明 |
| --- | --- |
| 操作系统 | Windows 10 / Windows 11，64 位 |
| 程序架构 | Windows x86-64 |
| 建议分辨率 | 1920 × 1080 |
| 默认显示方式 | 全屏启动 |
| 主要输入方式 | 鼠标，辅以 Esc 键 |
| Unity 编辑器 / SDK | 游玩时无需安装 |
| 联网 | 余烬与商店解锁的本机保存无需联网；下载与上传需要网络 |
| 其他平台 | 本仓库未提供 macOS、Linux、Android 或 Web 构建 |

v0.03 独立 ZIP 约 **51.94 MiB**，完整解压内容约 **128.55 MiB**。下载与解压时请为压缩包和解压文件同时预留空间。自动生成的仓库发布包还可能包含根目录版本 ZIP，体积会更大。

目前没有经过测定的最低 CPU、内存、显卡或帧率指标，因此这里不列出未经验证的硬件配置。

## 基本操作

以下操作依据试玩包内的 [操作说明](<元素回廊v0.03/操作说明.txt>)整理。

| 操作 | 使用方式 |
| --- | --- |
| 点击出牌 | 鼠标左键点击手牌选中，再点击敌人出牌 |
| 拖拽出牌 | 将手牌直接拖到敌人身上 |
| 结束回合 | 点击界面右侧的“结束回合”按钮 |
| 切换卡牌说明 | 使用“简介 / 详细”切换卡牌描述 |
| 查看卡池背包 | 点击左下角的“卡池背包” |
| 暂停 | 按 Esc 打开暂停菜单 |
| 继续或重开 | 在暂停菜单中选择“继续”“重新开始”或“返回主界面” |

建议首次游玩时先查看卡牌的详细描述，再选择手牌和目标；本回合操作结束后，使用右侧按钮推进回合。具体卡牌效果、费用与敌人行为以游戏界面为准。

## 存档与本机数据

- **余烬与商店解锁自动保存在本机**，不需要手动点击保存，也不需要联网。
- 此处确认的是上述长期进度；不据此承诺进行中的战斗能够在退出后恢复。
- 当前发布说明没有标注确切存档文件位置，也没有说明云存档或跨设备同步机制。
- 反馈进度异常时，请附上版本号、退出前后的操作及能否稳定复现。迁移设备或清理本机数据前，先确认实际存档位置与备份方式。

## 仓库结构

下面展示当前工作目录的主要内容。版本升级时，试玩目录名和版本 ZIP 名可能变化。

```text
ElementCorridor/
├─ 元素回廊v0.03/                    # 完整 Windows 试玩构建
│  ├─ ElementCorridor.exe            # 游戏启动入口
│  ├─ ElementCorridor_Data/          # 场景、资源与托管程序集
│  │  ├─ Managed/                   # 游戏及 Unity 的 .NET 程序集
│  │  ├─ Plugins/x86_64/            # 64 位原生插件
│  │  └─ Resources/                 # Unity 运行资源
│  ├─ MonoBleedingEdge/             # 随构建附带的 Mono 运行环境
│  ├─ D3D12/                        # 随构建附带的图形运行组件
│  ├─ UnityPlayer.dll               # Unity 播放器
│  ├─ UnityCrashHandler64.exe        # Unity 崩溃处理组件
│  ├─ dstorage.dll / dstoragecore.dll
│  └─ 操作说明.txt
├─ 元素回廊v0.03.zip                 # 独立版本压缩包
├─ .github/workflows/package.yml     # GitHub 自动打包与 Release 发布
├─ .gitattributes                    # 换行与导出排除规则
├─ .gitignore                        # 本地产物等忽略规则
├─ 上传更新.cmd                       # Windows 双击上传入口
├─ 上传更新.ps1                       # 提交、打包、推送脚本
├─ README.md
└─ dist/                            # 本地生成目录，不提交到 Git
   └─ ElementCorridor.zip
```

运行依赖通常不需要玩家手工修改；替换版本时应使用完整构建，避免混用不同版本的 EXE、DLL 与资源文件。

## 技术与开发说明

根据当前构建文件，播放器版本为 **Unity 6000.6.7f1**，目标平台为 **Windows x86-64**。构建携带 Mono 运行环境及 `Assembly-CSharp.dll` 等托管程序集。

当前仓库没有完整的 `Assets`、`Packages`、`ProjectSettings` 工程目录，也没有可直接编辑的游戏 C# 源码。因此：

- 玩家可直接运行已构建的试玩版。
- 维护者可更新版本包、说明文档和发布流程。
- 玩法、场景、UI 或素材的开发应在原始 Unity 工程中完成，再将新的 Windows 构建放入此仓库。
- 自动发布工作流只打包已经提交的文件，**不会调用 Unity 编译游戏**。

当前版本号依据目录与压缩包命名记录为 v0.03；仓库内没有足以核对具体功能变化的逐版更新日志。后续发布建议补充新增内容、修复问题与存档兼容说明。

## 维护与上传新版本

### 准备工作

- 安装 Git for Windows，并确保终端可以运行 `git --version`。
- 使用对本仓库具有写入权限的 GitHub 账号；首次推送按提示在浏览器完成认证。
- 确认 Git 提交身份已经设置：

```powershell
git config user.name "你的名字"
git config user.email "你的提交邮箱"
```

以上命令在仓库目录执行，仅配置当前仓库。Git 提交身份与 GitHub 登录是两个不同设置。

### 推荐更新步骤

1. 在原始 Unity 工程中完成修改并导出完整 Windows 64 位构建。
2. 将新试玩构建和需要保留的版本 ZIP 放到本仓库目录；移除被替换的旧文件，避免留下混合版本。
3. 从本仓库中的新构建启动游戏，检查启动入口、基本操作及操作说明是否一致。
4. 更新本说明中的版本号、目录名称与必要的版本变化说明。
5. 执行 `git status --short` 检查本次修改，再双击 [上传更新.cmd](<上传更新.cmd>)。
6. 按提示完成 GitHub 登录，等待推送结束，再到 [Actions](https://github.com/MaiXiang-LuoYu/ElementCorridor/actions) 确认打包任务成功。
7. 打开对应 Release，下载并抽查新发布的 ZIP。

上传脚本会执行 `git add --all`，因此本仓库内所有未被忽略的新增、修改和删除都会被纳入提交。目录改名也会在这次操作中一起记录。上一级或其他目录中的游戏文件不会自动同步过来。

### 一键上传脚本的行为

[上传更新.ps1](<上传更新.ps1>)依次执行：

1. 暂存本仓库的全部改动。
2. 有暂存改动时创建提交；没有改动时跳过提交。
3. 从当前 `HEAD` 生成本地 `dist/ElementCorridor.zip`。
4. 将 `main` 分支推送到 `origin`，并设置分支跟踪关系。

可以在 PowerShell 中指定本次提交说明：

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\上传更新.ps1 -Message "发布 v0.04：填写本次改动"
```

**保存文件不会触发上传。** 需要运行脚本或手动推送。没有新提交时，重复运行脚本可以重试上传，但远程没有发生更新就不会产生新的 push 打包任务。

### 直接将版本 ZIP 发布到新 Release

如果只需要把已打包的游戏上传到 Releases，双击 [发布新版本.cmd](<发布新版本.cmd>)。脚本会选择与它同目录下**最后修改时间最新的 ZIP**，先创建草稿 Release，上传并核对附件大小后再正式发布。文件名建议包含版本号，例如 `元素回廊v0.04.zip`。

脚本使用 [publish-release.ps1](<publish-release.ps1>)，默认从 `origin` 读取 GitHub 仓库地址，复用 Git Credential Manager 的登录与本机 Git 代理设置，无需安装 GitHub CLI。也可以通过当前进程的 `GH_TOKEN` 或 `GITHUB_TOKEN` 提供具有目标仓库内容写入权限的令牌，不要把令牌写进文件。

```powershell
# 只检查所选文件和发布信息，不创建 Release
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\publish-release.ps1 -DryRun

# 明确指定 ZIP、标签与版本说明
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\publish-release.ps1 -ZipPath ".\元素回廊v0.04.zip" -Tag "v0.04" -Title "元素回廊 v0.04" -Notes "填写本版更新内容"
```

默认标题取 ZIP 文件名，标签由文件名中的版本号、时间戳和随机后缀组成，每次创建新版本；指定的标签已有 Release 时会报错，不覆盖旧附件。Release 标签默认关联远程仓库的默认分支当前提交。这个脚本不提交或推送本地文件，也不触发 Unity 构建或仓库自动打包，ZIP 可以不加入 Git 跟踪。没有新版本 ZIP 时会提示错误；不会自动选取 `dist/` 中的归档。

上传失败时保留草稿供检查，可在 Releases 页面手动完成或删除；再次运行默认会创建另一个新草稿。`-DryRun` 可提前核对选取的文件，避免同目录有多个 ZIP 时发布错版本。

### 手动提交与推送

```powershell
git status --short
git add --all
git commit -m "填写本次改动"
git push -u origin main
```

手动推送到 `main` 同样会触发 GitHub 自动发布，但不会执行本地上传脚本中的 ZIP 生成步骤。

## 自动打包与发布

工作流配置见 [package.yml](<.github/workflows/package.yml>)。

| 项目 | 实际行为 |
| --- | --- |
| 触发条件 | 推送到 `main`；或在 GitHub Actions 手动运行 |
| 运行环境 | GitHub 托管的 `ubuntu-latest` |
| 打包命令 | `git archive --format=zip --prefix=ElementCorridor/ --output=ElementCorridor.zip HEAD` |
| ZIP 内容来源 | 本次检出的 Git 提交 |
| ZIP 最外层目录 | `ElementCorridor/` |
| Release 标签 | `build-` 加完整提交 SHA |
| Release 标题 | `ElementCorridor` 加提交 SHA 的前 7 位 |
| 下载附件名 | `ElementCorridor.zip` |
| 重跑相同提交 | 已有对应 Release 时，替换同名 ZIP 附件 |
| 发布权限 | 工作流使用 GitHub 提供的 `GITHUB_TOKEN`，需要 `contents: write` |

在 GitHub Actions 页面选择 **Package project ZIP → Run workflow** 可以手动打包远程已有提交。本地未推送的修改不会进入这个包。

### 哪些内容会进入 ZIP

当前 [.gitattributes](<.gitattributes>)通过 `export-ignore` 排除 `.gitattributes`、`.gitignore`、`.github`、根目录 README 及匹配的上传脚本。Git 自身的 `.git` 元数据不属于归档内容；本地 `dist/` 被 [.gitignore](<.gitignore>)忽略，也不会进入归档。

试玩目录中的操作说明会随游戏保留。根目录中已提交的版本 ZIP **仍会进入自动发布包**，因此包中可能同时存在解压后的游戏文件和一份独立版本 ZIP。这是当前归档规则的实际结果；上传脚本不会自动删除旧版 ZIP，也不会只挑选最新版本。

本地 ZIP 与远程 Release 附件都使用 `git archive` 生成。上传失败时，本地提交及已经生成的 ZIP 会保留；恢复连接或完成登录后重新运行脚本即可。

## 常见问题

### 程序打不开，提示缺少 DLL 或找不到数据目录

先确认已经完整解压，且 EXE、`UnityPlayer.dll`、`ElementCorridor_Data`、`MonoBleedingEdge` 等仍处于原来的相对位置。不要把 EXE 单独移动到桌面，也不要直接在压缩包中启动。

### Windows 提示“已保护你的电脑”

先核对下载来源是否为本仓库发布页。确认来源可信后，可根据 Windows 提示选择“更多信息”并决定是否继续运行。

### 上传报 `Connection was reset`、TLS 错误或连接超时

这些信息表示连接阶段出现问题，不代表本地提交丢失。先检查网络及代理软件是否可用。

本机此前通过为当前仓库配置本地代理解决了 GitHub 连接问题。仓库级代理设置只保存在本机 `.git/config`，不会随项目下载到其他电脑。可以查看：

```powershell
git config --local --get http.proxy
```

确实需要代理时，按自己代理软件提供的地址设置，例如：

```powershell
git config --local http.proxy http://127.0.0.1:26561
```

这里的端口是本机曾使用的示例，不是项目固定要求。更换代理端口时应同步修改；改用可直接访问 GitHub 的网络时，可移除旧设置：

```powershell
git config --local --unset http.proxy
```

### 提示在浏览器认证，或无法读取 GitHub 用户名

按 Git Credential Manager 的提示在浏览器完成登录，确认使用的账号具有仓库写入权限，再运行脚本。无需把 GitHub 密码或令牌写入脚本。

### 推送被拒绝，提示远程包含本地没有的提交

先执行 `git fetch origin`，检查并合并远程改动，解决冲突后再推送。上传脚本不会自动合并冲突，也不会强制覆盖远程历史。

### 推送成功，但 Releases 还没有新的 ZIP

推送成功只表示代码和文件已上传，自动发布仍需要时间。打开 [Actions](https://github.com/MaiXiang-LuoYu/ElementCorridor/actions)，检查对应提交的 **Package project ZIP** 任务。失败时查看具体步骤日志；修复后可以重新运行工作流。若失败步骤涉及创建 Release，请检查 Actions 是否启用及仓库是否允许工作流写入内容。

### GitHub 提示文件大于推荐的 50 MiB

v0.03 根目录 ZIP 约为 51.94 MiB，会触发大文件提醒。此前上传已成功，这类提醒不等于推送失败。普通 Git 对单个文件的限制为 100 MiB，后续更大的成品包宜通过 Releases 附件分发，或根据维护需求采用 Git LFS。

频繁将完整二进制构建和 ZIP 同时提交会使 Git 历史逐渐增大。仅在后续提交中删除旧文件，并不会清除已经进入历史的数据。

### Git 日志里的中文文件名显示成 `\345\205…`

这是 Git 对非 ASCII 路径的转义显示。需要在当前仓库直接显示中文时，可以执行：

```powershell
git config --local core.quotepath false
```

## 反馈与使用说明

请通过 [GitHub Issues](https://github.com/MaiXiang-LuoYu/ElementCorridor/issues) 反馈问题，并尽量附上：

- 版本号或对应 Release / 提交编号。
- Windows 版本、分辨率，以及问题是否每次都会出现。
- 从启动游戏到问题发生的复现步骤。
- 预期结果与实际结果。
- 截图、报错文本；涉及进度时说明余烬或商店解锁的变化。

当前仓库未提供许可证文件；使用、修改或再分发代码、素材及构建产物前，请联系项目维护者确认授权范围。
