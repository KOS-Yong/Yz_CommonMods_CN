# Yz_我的常用模组汉化补全（Yz_CommonMods_CN）

补全 **常用模组**，以及 **LC_Chinese_Project（V81 TEST CHN）本体**没有覆盖到的中文文本。

> 由 AI 生成，人工核验。

## 交流与反馈

- 交流群（QQ）：**1135347402**
- 漏翻、错译、规则冲突、想补哪个模组，都可以进群发截图或文本；带上模组名和出现位置（配置页 / 提示条 / 终端 / 监控墙）最好定位。
- 本包不修改任何模组的程序行为，只补中文文本；翻译有问题不会影响存档与联机。

## 源码

- 仓库：https://github.com/KOS-Yong/Yz_CommonMods_CN
- 规则、预加载补丁、配置插件与维护脚本都在里面，欢迎直接提 issue / PR 补译或指错。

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


安装后请**启动一次游戏**：本包会在启动时把规则文件部署到
`BepInEx/config/V81TestChn/custom-translations/`，并生成自己的配置文件
`BepInEx/config/CommonMods_CN.cfg`。规则与 LC 汉化项目的公共目录（`custom-localization/`）分属不同目录，
互不干扰、互不覆盖。

## 工作原理

| 组成 | 位置 | 作用 |
| --- | --- | --- |
| 预加载补丁 | `BepInEx/patchers/CommonMods_CN/CommonMods_CN.Patcher.dll` | 在**所有插件加载之前**按配置把规则部署进 LC 汉化项目读取的目录，并校正其上限；不改游戏程序集、不改其他模组的行为 |
| 规则库 | `BepInEx/patchers/CommonMods_CN/rules/{scrap,enemies,hud,config}/` | 四类规则源文件，按配置选择性部署 |
| 配置项插件 | `BepInEx/plugins/CommonMods_CN/CommonMods_CN.dll` | 只挂配置项，方便在 LethalConfig / BepInEx 配置管理器里查看和修改；不含任何游戏逻辑 |

## 配置项

配置文件：`BepInEx/config/CommonMods_CN.cfg`（也可在 LethalConfig 里改）。
**改完需要重启游戏生效**——规则在启动阶段一次性部署，游戏中途改不会立即变化。

### 1. 是否进行补全（`EnableFullLocalization`，默认 `true`）

关闭后不加载本包任何规则，等同卸载（但不会删除文件），便于判断"卡顿是不是本包引起的"。

补全的代价：游戏里每一段文本都要多走一次查表和正则匹配，规则越多开销越大。
本包 577 条规则在正常机器上开销很低，但低配机器在**打开配置页、切换语言、监控墙刷新**时可能感到掉帧。
若出现这种情况，可关闭本项，或把下面的范围改成"仅废料与敌人"。

### 2. 汉化范围（`Scope`，默认 `全部`）

| 取值 | 加载内容 | 用途 |
| --- | --- | --- |
| `全部` | 废料 + 敌人 + 界面提示 + 配置页 | 默认，覆盖最全 |
| `仅废料与敌人` | 只加载物品/废料名与怪物名 | 规则最少、最省性能 |
| `仅界面与提示` | HUD、监控墙、提示（跳过条数最多的配置页） | 卡顿主要来自配置页时的折中方案 |
| `关闭` | 不加载任何规则 | 等同于第 1 项关掉 |

> 注意：当前 0.0.1 的规则集中在 `hud` 与 `config` 两类，`scrap`、`enemies` 两个目录还是空的
> （原版废料与敌人名已由 LC 汉化项目覆盖）。所以选"仅废料与敌人"等于本次不加载任何规则，
> 日志里会有一条明确提示；想减轻卡顿请用"仅界面与提示"。

### 3. 按汉化条数自动调整正则上限（`AutoRaiseLimits`，默认 `true`）

LC 汉化项目对自定义规则有数量上限（`MaxRegexRules`、`MaxIgnoreCaseRules`、`MaxExactRules`、`MaxLoadedFiles`），
超出部分会被静默丢弃，表现为"有些文本没变成中文"。

开启本项后，启动时按目录里**实际规则条数**重新计算这些上限：只在不够时上调（多留 64～256 条余量），
永远不会调低，也不会覆盖你手工调过的大值。实际上调情况会写进 `BepInEx/LogOutput.log`。

### 4. `VerboseLog`（默认 `false`）

打开后把本次部署的每个文件、条数、上限变化都打到日志，排查用。

## 覆盖范围

| 分类 | 文件 | 内容 |
| --- | --- | --- |
| `config` | `mod-names` | 配置页左侧模组显示名（Hitmarker、ShipInventoryUpdated、ImprovedBeltBag、Terminal Api、Advanced Spectator 等） |
| `config` | `config-sections` | 配置页分区标题（`[Values]`、`[Message Settings]`、`[Category.Tools]` 等） |
| `config` | `config-values` | 下拉值、按钮、枚举（`Clean&Save`、`NativeBackend`、`CompassMode` 等） |
| `config` | `enums` | 门样式、无线电主题、时钟格式等选项名 |
| `config` | `config-names` | 配置项名称（名牌、飞船库存、腰包、再生、夜视、命中标记、飞船内饰等） |
| `config` | `config-labels` | 配置页条目名全量补全（含 LethalConfig 给已改动条目加的 `* ` 前缀形态） |
| `config` | `config-page-rest` | 配置页其余英文：数字面板标签、YES/NO、常见选项值 |
| `config` | `config-ui-sentences` | 配置页说明性短句（状态栏、空列表提示、自动保存提示等） |
| `hud` | `monitor-wall` | 飞船监控墙整块面板：飞船废料、剩余废料、存活玩家、累计死亡、公司指标、环绕中、已降落、玩家血量、合计件数（数字与颜色全部保留） |
| `hud` | `ui-and-tips` | 加入飞船提示、航线发现弹窗、通用交互提示、TooManyEmotes 表情名、Y4NGZ HUD 设置帮助文本 |

合计 **577 条**（精确 411 / 忽略大小写 153 / 正则 13），其中配置页相关 505 条。

## 卸载

删除 `BepInEx/patchers/CommonMods_CN/`、`BepInEx/plugins/CommonMods_CN/`、
`BepInEx/config/CommonMods_CN.cfg` 和 `BepInEx/config/V81TestChn/custom-translations/CommonMods_CN-*.cfg` 即可，
不会留下其他残留。

## 与其他汉化包的边界

- **不同目录**：本包只写 `config/V81TestChn/custom-translations/`；LC_Chinese_Project 自带规则与剧情模组的汉化在 `config/V81TestChn/custom-localization/`（含各分类子目录）。
- **不同前缀**：本包文件一律 `CommonMods_CN-` 开头，补丁每次启动只清理该前缀的旧文件，不删除、不覆盖任何其他来源的规则。
- **零重复**：577 条规则与 `custom-localization/` 现有 5764 个键做过逐一比对，重复 0 条（已在原汉化里的条目本包不再定义，避免译名打架）。

## 从源码构建

需要 .NET SDK（8.0 及以上即可，编译目标是 netstandard2.0 / netstandard2.1）和一份带 BepInEx 的《致命公司》。

```powershell
# 路径按自己的环境传；默认值按 Steam 常规安装位置推算
$game = "D:\Steam\steamapps\common\Lethal Company"

# 预加载补丁（负责部署规则）
dotnet build src\CommonMods_CN\CommonMods_CN.Patcher.csproj -c Release -p:GameDir="$game"

# 配置插件（把配置项挂进 BepInEx 配置体系，LethalConfig 才会显示本包配置页）
dotnet build src\CommonMods_CN.Plugin\CommonMods_CN.Plugin.csproj -c Release -p:GameDir="$game"
```

产物对应关系：

- `src\CommonMods_CN\bin\Release\netstandard2.0\CommonMods_CN.Patcher.dll` → `BepInEx\patchers\CommonMods_CN\`
- `src\CommonMods_CN.Plugin\bin\Release\netstandard2.1\CommonMods_CN.dll` → `BepInEx\plugins\CommonMods_CN\`

只改规则（`BepInEx\patchers\CommonMods_CN\rules\` 下的 cfg）不需要重新编译，规则是启动时读的；`tools\` 下是维护脚本，用法见脚本头注释。
