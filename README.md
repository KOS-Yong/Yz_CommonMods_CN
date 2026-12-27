# Yz_我的常用模组汉化补全（Yz_CommonMods_CN）

补全 **常用模组**，以及 **LC_Chinese_Project（V81 TEST CHN）本体**没有覆盖到的中文文本。

> 由 AI 生成，人工核验。已在 V81 测试整合包实测：规则加载正常，两个开关关闭后可完整回退英文。

## 交流与反馈

- 交流群（QQ）：**1135347402**
- 漏翻、错译、规则冲突、想补哪个模组，都可以进群发截图或文本；带上模组名和出现位置（配置页 / 提示条 / 终端 / 监控墙）最好定位。
- 本包不修改任何模组的程序行为，只补中文文本；翻译有问题不会影响存档与联机。

## 源码

- 仓库：https://github.com/KOS-Yong/Yz_CommonMods_CN
- 插件源码、规则文件与维护脚本都在里面，欢迎直接提 issue / PR 补译或指错。

## 前置

| 模组 | 版本 |
| --- | --- |
| BepInExPack | 5.4.2100+ |
| LC_Chinese_Project（V81 TEST CHN） | 3.4.1+ |
| LethalConfig | 1.4.6+（可选，装了才能在游戏内看到本包配置页） |

## 安装

拖入整合包（r2modman / Gale 的 profile）或游戏根目录即可，无需额外设置：

- 整合包：解压后把 `BepInEx` 文件夹放进 profile 根目录，与其他模组并列。
- 游戏根目录：把 `BepInEx` 文件夹与游戏内已有的 `BepInEx` 合并。

> ⚠️ **只取 `BepInEx` 这一个文件夹，不要把整包解压到 profile 根目录。**
> 包根目录的 `manifest.json` / `icon.png` / `README.md` / `CHANGELOG.md` 是给 Thunderstore 上传用的元数据，
> 一旦被解压进 profile 根，会顶掉整合包自己的同名文件，把包结构搞乱。
> 手上只有发布包时，请用压缩软件只把其中的 `BepInEx` 目录拖进去。


安装后请**启动一次游戏**：本包插件会在启动时把自己那份规则部署到
`BepInEx/config/V81TestChn/custom-translations/CommonMods_CN/`，并生成自己的配置文件
`BepInEx/config/CommonMods_CN.cfg`。规则文件按类型命名（`config.cfg`、`config-info.cfg`、`hud.cfg`），
不带模组前缀，靠 `CommonMods_CN` 这个子目录区分归属，与 LC 汉化项目自带规则互不覆盖。

## 工作原理

本包是**单个 BepInEx 插件**，没有预加载补丁：

| 组成 | 位置 | 作用 |
| --- | --- | --- |
| 插件本体 | `BepInEx/plugins/LC_Yongzi-Yz_CommonMods_CN/CommonMods_CN.dll` | 注册配置项；启动时按勾选把规则部署进中文包读取的目录，并校正其上限；勾选改动即时重铺并通知中文包重读 |
| 规则库 | `BepInEx/plugins/LC_Yongzi-Yz_CommonMods_CN/rules/` | 按类型命名：`config.cfg` + `config-info.cfg`（配置页，拆两份避开单文件上限）、`hud.cfg` 部署给中文包；`monitor.cfg`、`suits.cfg` 由插件自己读取 |
| 运行时补译 | 同 DLL 内的 TMP 文本补丁 | 监视器墙的指标文本会被中文包的全局钩子整类跳过，这里在文本赋值之后再补一次 |
| 服装名替换 | 同 DLL 内的 TMP 文本补丁 | MoreSuits 一类模组直接用贴图文件名当服装名，这里在显示层换成中文（衣柜提示、终端 Suits 列表） |

## 配置项

配置文件：`BepInEx/config/CommonMods_CN.cfg`（也可在 LethalConfig 里改）。
[02 汉化范围] 里的勾选项改完即时生效；`EnableFullLocalization` 与 [03 性能] 两项仍需重启游戏生效。

### 1. 是否进行补全（`EnableFullLocalization`，默认 `true`）

关闭后不加载本包任何规则，等同卸载（但不会删除文件），便于判断"卡顿是不是本包引起的"。

补全的代价：游戏里每一段文本都要多走一次查表和正则匹配，规则越多开销越大。
本包约 5400 条规则在正常机器上开销很低，但低配机器在**打开配置页、切换语言、监控墙刷新**时可能感到掉帧。
若出现这种情况，可关闭本项，或在下面只勾选需要的那一块。

### 2. 汉化范围（两个开关，默认全开）

只分两块，**勾哪个就汉化哪一块，取消勾选立即撤回，不用重启游戏**
（在 LethalConfig 里改完点“应用”，再把对应界面关掉重开即可看到变化）。

| 开关 | 键名 | 汉化内容 |
| --- | --- | --- |
| 汉化模组配置页 | `LocalizeConfigPage` | 配置菜单左侧模组名、分区标题、配置项名称、说明文字、下拉选项与枚举 |
| 汉化游戏界面 | `LocalizeGameInterface` | 飞船监视器墙、抬头显示与交互提示 |

卡顿主要来自条数最多的配置页，只想留游戏内提示时可把配置页那项取消勾选。

### 3. 按汉化条数自动调整框架上限（`AutoRaiseLimits`，默认 `true`）

LC 汉化项目对自定义规则有数量上限（`MaxRegexRules`、`MaxIgnoreCaseRules`、`MaxExactRules`、`MaxLoadedFiles`），
超出部分会被静默丢弃，表现为"有些文本没变成中文"。
另有一条**单文件大小上限** `MaxConfigFileBytes`（默认 262144 字节）：某个规则文件超过它，会被**整份跳过**，
那个文件里的规则一条都不会生效——这与条数超限一样，都表现为"改了没用"。

开启本项后，启动时按目录里**实际规则条数与最大文件字节数**重新计算这些上限：只在不够时上调
（条数多留 64～256 条余量，文件大小多留 128 KB），永远不会调低，也不会覆盖你手工调过的大值。
实际上调情况会写进 `BepInEx/LogOutput.log`。

### 4. `VerboseLog`（默认 `false`）

打开后把本次部署的每个文件、条数、上限变化都打到日志，排查用。

## 覆盖范围

| 文件 | 内容 |
| --- | --- |
| `config.cfg` | 配置页的配置项名称（LethalConfig 每行左侧名称）（共 3812 条） |
| `config-info.cfg` | 配置页的说明文字、模组显示名、分区标题、按钮与句子、下拉值、枚举，以及后补的补充条目（共 1557 条） |
| `hud.cfg` | 飞船监控墙兜底正则、加入提示、航线弹窗、交互提示、表情名、HUD 帮助文本（共 65 条） |
| `monitor.cfg` | 监视器墙标题与数值，由插件在文本赋值后替换，不部署进翻译规则目录（共 32 条） |
| `suits.cfg` | 自定义服装名（MoreSuits 一类模组取贴图文件名当名字），由插件在显示层替换（共 49 条） |

配置页为什么要拆两份：它的内容量已超过汉化框架的单文件上限（`MaxConfigFileBytes` 262144 字节），
超了会被整份跳过。拆分后 `config.cfg` 195 KB、`config-info.cfg` 112 KB，都留有余量，
两份同属"模组配置页"这一个开关，一起部署、一起撤销。

合计 **5515 条**，其中 `config.cfg` + `config-info.cfg` + `hud.cfg` 共 5434 条部署进
`custom-translations/CommonMods_CN/`，`monitor.cfg` 32 条与 `suits.cfg` 49 条由插件自己读取。

终端星球目录（MOONS）与星球 INFO 页不在本包范围内：星球名、括注格式与界面口径一律沿用
LC_Chinese_Project 自带的汉化，本包不重命名、不改格式、不与它抢译名。

## 卸载

删除 `BepInEx/plugins/LC_Yongzi-Yz_CommonMods_CN/`、`BepInEx/config/CommonMods_CN.cfg` 与
`BepInEx/config/V81TestChn/custom-translations/CommonMods_CN/` 即可，不会留下其他残留。

## 与其他汉化包的边界

- **独立子目录**：本包规则单独放在 `config/V81TestChn/custom-translations/CommonMods_CN/` 下，
  插件每次启动只清理这个子目录与早期版本铺在目录根的 `CommonMods_CN-*.cfg`，不删除、不覆盖任何其他来源的规则。
- **零重复**：部署的规则与原汉化现有条目做过逐一比对，重复 0 条（已在原汉化里的条目本包不再定义，避免译名打架）。