# 生成 config-labels.cfg：把 LethalConfig 配置页里仍然英文的条目名全部补成中文
# 数据来源：LC_Chinese_Project 的 untranslated-texts.csv 里 objectPath 命中配置菜单且末段为 ConfigNameLabel 的行
# 同时处理 LethalConfig 的“已修改”星号前缀（* 名字）与不带星号的两种形态
param(
    [string]$Csv = 'D:\Mods\R2\LethalCompany\profiles\V81_Yz_Wesleys_Moons\BepInEx\plugins\Aueser-LC_Chinese_Project\V81TestChn\logs\untranslated-texts.csv',
    [string]$RulesDir = 'C:\Users\18900\Doubao\chats\2026-12-25\new-chat\CommonMods_CN\BepInEx\patchers\CommonMods_CN\rules\config',
    [string]$OutFile = 'CommonMods_CN-config-labels.cfg'
)

$mapText = @'
Locale=语言
Weather Selection Algorithm=天气选择算法
Allow=允许
Enabled=已启用
Color Theme=配色主题
Render Distance=渲染距离
RestoreFullHealthOnRevive=复活时恢复满血
RevivesPerPlayer=每人复活次数
ReviveTime=复活时间
Rim Sheen=边缘高光
ScanCommandUsesExactAmount=扫描指令按实际数量扣费
ScannableTools=可扫描工具
ScrapAmountWeatherMultipliers=废料数量天气倍率
ScrapValueWeatherMultipliers=废料价值天气倍率
ScrapEaterChance=吃废料概率
SellKnives=允许出售刀具
SellGifts=允许出售礼物
SellShotguns=允许出售霰弹枪
ShareEverything=共享全部收益
ShipDoorAccess=飞船门权限
ShipMonitor1=飞船监控 1
ShipMonitor2=飞船监控 2
ShipMonitor3=飞船监控 3
ShipMonitor4=飞船监控 4
ShipMonitor5=飞船监控 5
ShipMonitor6=飞船监控 6
ShipMonitor7=飞船监控 7
ShipMonitor8=飞船监控 8
2. Always unlocked=2. 始终解锁
4. Allow Enemy Triggering=4. 允许敌人触发
Multiplier=倍率
Capacity=容量
Regeneration Power=再生强度
Regeneration Power Outside Ship=船外再生强度
Ticks Per Regeneration=每次再生 tick 数
Ticks Per Regeneration Outside Ship=船外再生 tick 数
Enable Regeneration Outside Ship=启用船外再生
MaskedEntitiesWearMasks=面具人戴面具
MaskedEntitiesCopyPlayerLooks=面具人复制玩家外观
MaskedEntitiesShowPlayerNames=面具人显示玩家名
MaskedEntitiesSpinOnRadar=面具人在雷达上旋转
MaskedEntitiesReachTowardsPlayer=面具人伸手抓玩家
Enable Realistic Masked=启用写实面具人
Per Profile Cosmetics=按配置档案保存外观
MenuMusicVolume=菜单音乐音量
MusicVolume=音乐音量
MessageFontSize=消息字号
Night Vision Light Intensity=夜视灯光强度
Night Vision Light Range=夜视灯光范围
NumberKeysSwitchItemSlots=数字键切换物品栏
OvertimeBonusType=加班奖励类型
RegularTeleporterCooldown=普通传送器冷却
InverseTeleporterCooldown=反向传送器冷却
Path Update Rate (Hz)=路径更新频率（Hz）
PersistentEmoteCredits=表情积分持久保留
PersistentUnlocks=解锁持久保留
PersistentUnlocksGlobal=全局解锁持久保留
PurchaseEmotesWithDefaultCredits=用默认积分购买表情
Player Count=玩家数量
PlayHitmarkerSound=播放命中音效
HitmarkerImageSize=命中标记大小
qualityOverrides=画质覆盖项
Per-Item Overrides=逐物品覆盖
Reduce Report And Card Motion=减弱报告与卡片动画
Show Crosshair=显示准星
Show Weather Multipliers=显示天气倍率
ShowHitPoints=显示生命值
ShowLightningWarnings=显示雷击预警
ShowMoonPricesInTerminal=终端显示星球价格
Empty Bag Double Tap Window=空袋双击判定时间
Empty Bag Action=空袋操作
EnableLateJoin=允许中途加入
fov=视场角
sprintFov=冲刺视场角
hideVisor=隐藏面罩
HorizontalResolution=水平分辨率
Resize Inventory UI=缩放物品栏
Slots Per Row=每行格数
AutoSelectLaunchMode=自动选择起飞模式
SnapObjectsByDegrees=按角度吸附物体
Spawn outside nutcrackers=在船外生成胡桃夹子
StartingMoney=初始金钱
StartingMoneyFunction=初始金钱规则
ToggleRotateCharacterInEmote=表情中切换角色朝向
ToolEnabled=工具启用
Tooltips=提示浮窗
TwentyFourHourClock=24 小时制时钟
Clock Format=时钟格式
Unlock All Suits=解锁全部套装
Visor Blood Splash=面罩血迹
Voice Line Frequency=语音台词频率
WalkieUseShortcut=对讲机快捷键
Company Only=仅限公司时间
DeadBodyWeight=尸体重量
Disable=禁用
Disable Duration=禁用时长
DisableBoomboxRequirement=免除录音机条件
DisableChatLogRandomEmote=关闭聊天随机表情
DisableEmotingForSelf=禁止自己使用表情
DisableRaritySystem=关闭稀有度系统
DisplayShipParts=显示飞船部件
During Landing, Takeoff And Report=降落、起飞与写报告期间
Enable Enemy Fix=启用敌人修复
EnableChineseBrideAudioReplace=启用中式新娘音频替换
EnableDeathTombCollider=启用葬身点碰撞体
EnableDeathTombFallback=启用葬身点兜底
DropShipItemLimit=投放舱物品上限
Check Resolution Every Frame=每帧检查分辨率
ChatOpacity=聊天框不透明度
CarryWeightPenaltyMultiplier=负重惩罚倍率
AllowQuotaRollover=允许配额结转
At Stations=停靠站点时
Auto-Enable On Entry=进入时自动启用
AutoChargeOnOrbit=在轨道自动充电
Automatic Handbrake Pull=自动拉手刹
Automatic Handbrake Release=自动松手刹
BatteryMultiplier=电池倍率
Breath Volume=呼吸音量
Brightness (%)=亮度（%）
Cache retention (days)=缓存保留天数
EnableNetworking=启用联机同步
Fire Exit - Line Style=消防出口 · 线条样式
Main Entrance - Line Style=主入口 · 线条样式
Main Entrance - Line Width=主入口 · 线宽
Immersive Light=沉浸光照
Immersive Planet Card=沉浸星球卡
InfiniteReviteTime=无限复活时间
InfiniteReviveTime=无限复活时间
InsideSpawnMultiplier=室内生成倍率
InvertScrollDirection=反转滚动方向
I am a Party Pooper=我是个扫兴鬼
KeepItemsDuringTeleport=传送时保留物品
Language=语言
LanguagePicker=语言选择器
HUD Theme=HUD 主题
HUD Opacity=HUD 不透明度
First Day Clear Weather=首日晴天
FixItemsFallingThrough=修复物品穿地
FixItemsLoadingSameRotation=修复物品读档朝向
FlashlightToggleShortcut=手电开关快捷键
Fog Rendering Method=雾效渲染方式
ForceDisableMovingWhileEmoting=禁止边表情边移动
Glare=眩光
Glare Threshold=眩光阈值
Glass Depth=玻璃厚度
Grab Range=抓取距离
Heartbeat=心跳
Helmet Immersion=头盔沉浸感
HideClipboardAndStickyNote=隐藏写字板与便签
HideEmptySubtextOfScanNodes=隐藏扫描节点空副标题
HideShipCabinetDoors=隐藏飞船柜门
Monstrous Den Mission Enabled=巨兽巢穴任务：启用
Phantom Piper Mission Enabled=幻影吹笛人任务：启用
Zombie Mission Enabled=丧尸任务：启用
Zombie Apocalypse Mission Enabled=丧尸末日任务：启用
Stabbin Bros Mission Enabled=捅刀兄弟任务：启用
The Firing Squad Mission Enabled=行刑队任务：启用
Who let the puppies out Mission Enabled=谁放出了小狗任务：启用
Cleaner Rivals Mission Enabled=清洁工对手任务：启用
Dynamic Duo Mission Enabled=双人搭档任务：启用
Baboon Gang Mission Enabled=狒狒帮任务：启用
Bell Crab Mission Enabled=铃蟹任务：启用
Big Trouble Little Enemies Mission Enabled=小敌大麻烦任务：启用
Boomba Mission Enabled=蹦巴任务：启用
Boombopocalypse Mission Enabled=蹦巴末日任务：启用
Bracken Mission Enabled=布拉肯任务：启用
Bug Mafia Mission Enabled=虫子黑帮任务：启用
Butler Mission Enabled=管家任务：启用
Ethereal Enforcer Mission Enabled=虚灵执法者任务：启用
Infestation Mission Enabled=虫群侵染任务：启用
Janitor Mission Enabled=清洁员任务：启用
Last Months Interns Mission Enabled=上月实习生任务：启用
Last Years Interns Mission Enabled=去年实习生任务：启用
Left 4 Mask 2 Mission Enabled=求生面具 2 任务：启用
Lone Hawk Mission Enabled=孤鹰任务：启用
Maneater Mission Enabled=食人兽任务：启用
Manor Lord Mission Enabled=庄园之主任务：启用
Mask Outbreak Mission Enabled=面具爆发任务：启用
Giant Size Upgraded Mission Enabled=巨大化升级任务：启用
Good Boy Mission Enabled=好孩子任务：启用
Haunted Harpist Mission Enabled=闹鬼竖琴师任务：启用
Facility Keeper Mission Enabled=设施看守任务：启用
'@

$map = @{}
foreach ($line in ($mapText -split "`r?`n")) {
    $l = $line.Trim()
    if ($l -eq '' -or $l.StartsWith('#')) { continue }
    $i = $l.IndexOf('=')
    if ($i -lt 1) { continue }
    $k = $l.Substring(0, $i).Trim(); $v = $l.Substring($i + 1).Trim()
    if (-not $map.ContainsKey($k)) { $map[$k] = $v }
}

# 已有规则里出现过的原文，跳过，避免重复
$existing = @{}
foreach ($f in (Get-ChildItem $RulesDir -Filter *.cfg -File)) {
    foreach ($line in (Get-Content $f.FullName -Encoding UTF8)) {
        $l = $line.Trim()
        if ($l -eq '' -or $l.StartsWith('#')) { continue }
        if ($l -match '^(ignorecase:|i:)(.*)$') { $l = $Matches[2] }
        elseif ($l -match '^(regex:|r:|style:)') { continue }
        $i = $l.IndexOf('=')
        if ($i -lt 1) { continue }
        $existing[$l.Substring(0, $i).Trim().ToLowerInvariant()] = $true
    }
}

$cjk = '[\u4e00-\u9fff]'
$rows = Import-Csv $Csv
$obs = $rows | Where-Object {
    $_.objectPath -match '(?i)LethalConfig|ConfigList|ConfigMenu|SettingsMenu|ConfigEntry|ConfigItem' -and
    ($_.objectPath -split '/')[-1] -eq 'ConfigNameLabel' -and
    $_.text -notmatch $cjk
} | Select-Object -ExpandProperty text | Select-Object -Unique

$out = New-Object System.Collections.Generic.List[string]
$out.Add('# CommonMods_CN-config-labels.cfg')
$out.Add('# 我的常用模组汉化补全 —— 配置页条目名（LethalConfig 每行左侧名称）全量补全')
$out.Add('# 说明：LethalConfig 会给"已修改过"的条目名加 "* " 前缀，因此同名条目分别写了带星号与不带星号两条。')
$out.Add('')

$done = 0; $skip = 0; $unmapped = New-Object System.Collections.Generic.List[string]
foreach ($raw in ($obs | Sort-Object)) {
    $hasStar = $raw.StartsWith('* ')
    $name = if ($hasStar) { $raw.Substring(2) } else { $raw }
    if (-not $map.ContainsKey($name)) { $unmapped.Add($raw); continue }
    $target = if ($hasStar) { '* ' + $map[$name] } else { $map[$name] }
    $key = if ($hasStar) { '* ' + $name } else { $name }
    if ($existing.ContainsKey($key.ToLowerInvariant())) { $skip++; continue }
    $out.Add($key + '=' + $target)
    $existing[$key.ToLowerInvariant()] = $true
    $done++
}

$OutPath = Join-Path $RulesDir $OutFile
[IO.File]::WriteAllLines($OutPath, $out, (New-Object System.Text.UTF8Encoding($false)))

"生成: $OutPath"
"写出规则: $done 条   已存在跳过: $skip 条   未收录: $($unmapped.Count) 条"
if ($unmapped.Count) { '--- 未收录（需补词条） ---'; $unmapped | ForEach-Object { '  ' + $_ } }
