# 元素回廊 · 文档

Unity **6000.6.7f1** / Windows x64 / C#，单机卡牌构筑游戏。
代码在 `Assets/Scripts`，数据资产在 `Assets/Data`，编辑器工具在 `Assets/Editor`。

## 按问题跳转

| 要解决的问题 | 读这里 |
| --- | --- |
| 系统怎么组成、启动链路、UI 从哪来 | [core/ARCHITECTURE.md](core/ARCHITECTURE.md) |
| 战斗规则、伤害公式、印记与联动的数值 | [core/DOMAIN-LOGIC.md](core/DOMAIN-LOGIC.md) |
| 碰到术语：世界/阵营/印记/余烬/loop | [core/GLOSSARY.md](core/GLOSSARY.md) |
| 要跑起来、要打出 exe | [guides/本地运行与构建.md](guides/本地运行与构建.md) |
| 要跑逻辑自检、自动对局、截图验证 | [guides/编辑器自检与截图.md](guides/编辑器自检与截图.md) |
| 要把改动推上 GitHub、要发新版 | [guides/发布与上传.md](guides/发布与上传.md) |
| 查某张牌的伤害、AP、价格 | [reference/卡牌数据.md](reference/卡牌数据.md) |
| 查世界 / 敌人 / Boss 的数值表 | [reference/六面世界与敌人数值.md](reference/六面世界与敌人数值.md) |
| 查设置项的范围与生效方式 | [reference/设置界面.md](reference/设置界面.md) |
| 查存档文件在哪、字段叫什么 | [reference/本地持久化.md](reference/本地持久化.md) |
| 想知道某个设计为什么是现在这样 | [decisions/_summary.md](decisions/_summary.md) |

## 三个最容易踩的坑

1. **数据是脚本生成的**。卡牌、敌人、世界、联动值都写在 `Assets/Editor/AutoBuild.cs` 里，由「元素回廊/一键构建全部」写出 `.asset`。直接改 `.asset` 会在下次生成时被覆盖 —— 要改数值就改脚本。
2. **没有预制体**。7 个界面全部由 `UIManager.Build()` 用代码搭，场景里只挂 `GameManager`。
3. **没有弃牌堆**。每回合从整副卡池复制、洗牌、取前 N 张，所以不会出现「牌抽光了」。

## 文档须知
这给文档文件夹实际上是AI和人类交互的接口。AI生成速度很快，人对代码的理解需要时间，所以多人开发的瓶颈就变成了人类的理解速度。

| 角色 | 行为                               |
| --- |----------------------------------|
| 用户 | 读文档，少读代码。快速理解其他开发者的贡献，了解项目最前沿的动态 |
| AI agent | 读文档，写代码。统一项目调度，防止不同AI东一榔头西一榔头。   |
| AI agent | 写文档，改完代码就写文档，告诉大家你干了什么           |

## 分层约定

`core/` 稳定且不可猜错 · `guides/` 一次一个可完成任务 · `reference/` 查表 · `decisions/` 只记难回退的选择 · `working/` 未定稿草稿 · `archive/` 冻结历史。
