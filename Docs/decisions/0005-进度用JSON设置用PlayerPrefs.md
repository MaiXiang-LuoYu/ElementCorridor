# 0005 进度用 JSON 文件，设置用 PlayerPrefs

## 上下文

单机、离线、无账号。需要持久化的东西分成两类，性质不同：一类是玩家资产（余烬、天赋等级、已解锁卡牌），错了就是丢档；另一类是使用偏好（分辨率、音量、字号），错了重设一下就行。早期版本是网页版，进度存在 `localStorage` 里，迁移到 Unity 时需要一个对应物。

## 决定

- 进度：`SaveManager` 把 `SaveData` 序列化成 JSON，写到 `Application.persistentDataPath/save.json`。
- 设置：`SettingsManager` 用 `PlayerPrefs` 存 9 个键（`settings.*`）。

两套存储彻底分开，设置不写进 `save.json`，清档也不影响设置。

## 为什么

- 进度是玩家的东西，要人可读、可备份、可跨设备搬 —— JSON 文本文件满足这些。
- 设置是平台自己的便利，`PlayerPrefs` 在 Windows 上落在注册表 `HKCU\Software\ElementCorridor\元素回廊`，写读无需文件权限处理，也不会被玩家误删存档一起清掉。
- 分开之后，「存档损坏」和「设置异常」是两件独立的事，排查时不用互相怀疑。

## 后果

- 排查问题要分头看：进度问题看 `%USERPROFILE%\AppData\LocalLow\ElementCorridor\元素回廊\save.json`，设置问题看注册表。字段与键的全表在 `reference/本地持久化.md`。
- `settings.*` 的键名成了事实契约：改名等于丢弃老玩家的设置，必须写迁移（分辨率已经迁移过一次，从索引键改成了宽高键）。
- 进度没有版本号字段。将来改 `SaveData` 结构时，旧文件会用默认值填充缺失字段 —— 加字段安全，改语义不安全，到那时需要引入版本号与迁移。
- 读写都是「失败就吞掉并回退默认值」，不会中断游戏，但也意味着**写入失败时玩家不会收到任何提示**，只能从日志里的 `Debug.LogWarning` 看出来。
