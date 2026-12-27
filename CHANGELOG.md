# Changelog

## 0.1.0

配置页补全并接管右侧说明框。

- 规则目录按类型合并为单文件：`config.cfg`、`hud.cfg`、`monitor.cfg`、`suits.cfg`，文件名不再带包名前缀。
- 新增 LethalConfig 右侧「配置项说明」框的汉化：逐行翻译标题、说明与默认值，标题跟随「条目名」开关、说明跟随「说明文字」开关。
- 新增左侧模组列表名称接管，按译名表显示中文。
- 补全以下模组的配置页文本：保留物品槽核心 / 保留对讲机槽 / 增强旁观 / 理发师修复 / 引导出口 / 皮行者兼容 / 锁门阻挡敌人 / 双层飞船。
- 补全鬼灭之刃服装（DemonSlayerSuits / DemonSlayerHashiraSuits）：29 件服装名与配置页 3 个条目。
- 修正配置页条目名与说明框此前对下拉框、输入框等子类不生效的问题（改在子类重写的 GetDescription / UpdateAppearance 上接管，说明框按行拆标签翻译）。
- 补全 ModelReplacementAPI 的模组名、Debug Settings 分区、Generate Viewmodels 条目与说明。
- 补全 V81 终端光标守卫的模组名、条目名与说明。
- 配置页规则增至 5369 条，合计 5515 条（部署 5434 条）。

## 0.0.2

修复用整合包管理器（r2modman / Gale）安装时本包规则不生效的问题。

- 补丁原先按“固定向上两级”推算 BepInEx 目录；商店安装会在包外多套一层 `作者-包名` 文件夹，规则因此被部署到 `BepInEx/patchers/config/`，而 LC 汉化项目读取的是 `BepInEx/config/`。
- 改为从补丁所在目录向上查找 `BepInEx` 文件夹定位根路径，手动解压与整合包安装都会部署到正确位置；同时恢复按实际条数自动上调正则上限的判断。

## 0.0.1

首个版本，包含汉化规则与配置项两部分。

**汉化内容**

- **飞船监控墙**（regex，保留数字、颜色与金额）：飞船废料、剩余废料（含未扫描状态）、存活玩家、累计死亡、公司指标、环绕中、已降落、玩家血量、合计件数。
- **通用 UI 提示**：`<玩家> joined the ship.`、`Route Discovered!`、`ROUTE DISCOVERED! LOCATION: ...`、`Move / Insert : [LMB]`、自定义星球加载提示。
- **TooManyEmotes 表情名** 31 条。
- **Y4NGZ HUD 设置帮助文本** 19 条。
- **配置页**：模组显示名 27 项、分区标题 39 项、下拉值与按钮 20 项、门样式与时钟格式等选项 15 项。
- **配置项名称** 98 条（名牌、飞船库存、腰包、再生、夜视、命中标记、飞船内饰、材质颜色等）。
- 已在 LC 汉化项目默认规则中的条目不再重复收录。合计 264 条（精确 98 / 忽略大小写 153 / 正则 13）。

**配置项**

- 新增预加载补丁（`BepInEx/patchers/CommonMods_CN/`）：在所有插件加载之前，按配置把 `rules/{scrap,enemies,hud,config}` 里的规则部署到 `BepInEx/config/V81TestChn/custom-translations/`，只清理自己前缀的文件，不碰其他模组规则。
- 新增配置项插件（`BepInEx/plugins/CommonMods_CN/`），提供 4 个配置项：
  1. `EnableFullLocalization`：是否启用补全，需重启生效，含补全导致卡顿的说明。
  2. `Scope`：全部 / 仅废料与敌人 / 仅界面与提示 / 关闭，用于按需裁剪规则减轻卡顿。
  3. `AutoRaiseLimits`：按实际规则条数自动上调 LC 汉化项目的 `MaxRegexRules`、`MaxIgnoreCaseRules`、`MaxExactRules`、`MaxLoadedFiles`，只升不降。
  4. `VerboseLog`：输出部署明细到日志。
- 配置文件位置 `BepInEx/config/CommonMods_CN.cfg`，也可在 LethalConfig 中修改。
- 包内说明标注“由 AI 生成，人工核验”。
