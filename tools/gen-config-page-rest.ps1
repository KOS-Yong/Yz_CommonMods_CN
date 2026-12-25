# 生成 config-page-rest.cfg：配置页里除“设置名”之外还剩下的英文
# 覆盖：LethalConfig 模组列表里的模组名、方括号分区标题、ECDA 配置面板标签、开关的 YES/NO、常见枚举值
# 不覆盖（有意保留原文）：键盘按键名、分辨率、语言代码、字体文件名、模组简介长文本
param(
    [string]$Csv = 'D:\Mods\R2\LethalCompany\profiles\V81_Yz_Wesleys_Moons\BepInEx\plugins\Aueser-LC_Chinese_Project\V81TestChn\logs\untranslated-texts.csv',
    [string]$RulesDir = 'C:\Users\18900\Doubao\chats\2026-12-25\new-chat\CommonMods_CN\BepInEx\patchers\CommonMods_CN\rules\config',
    [string]$OutFile = 'CommonMods_CN-config-page-rest.cfg'
)

$mapText = @'
BagConfig=腰包配置
BagConfigTooltipFixed=腰包提示修复
BepInExFasterLoadAssetBundlesPatcher=资源包快速加载补丁
BetterSprayPaint=更好的喷漆
ChatCommandAPI=聊天指令拓展
ContextMenu=右键菜单
Emblem=徽记
ExternalCam=外部视角
Hitmarker=命中标记
ImprovedBeltBag=改良腰包
InternalCam=内部视角
KillItWithShovel=铲下亡魂
LC Fov=视场角调节
LC_TitleVideos=标题视频
LethalModUtils=模组工具库
LethalRegeneration=致命再生
LethalShipSort=飞船整理
Melanie Melicious - Pocket Room Library=Melanie Melicious 口袋房间库
MoveableSuits=可移动套装
NameplateTweaks=名牌调整
NightVisionConfig=夜视设置
OvertimeCalculator=加班费计算器
RuntimeIcons=运行时图标
ShipInventoryUpdated=飞船库存
SkinwalkersCompat=拟态者兼容
Terminal Api=终端 API
loaforcsSoundAPI=loaforcs 音效 API
[Advanced]=[高级]
[Category.Easter Egg]=[分类 · 彩蛋]
[Category.Knife]=[分类 · 刀具]
[Category.One Handed Scrap]=[分类 · 单手废料]
[Category.Shotgun]=[分类 · 霰弹枪]
[Category.Signs]=[分类 · 标牌]
[Category.Tools]=[分类 · 工具]
[Category.Two Handed Scrap]=[分类 · 双手废料]
[Chute]=[投放口]
[Custom Boot Text]=[自定义启动文本]
[Custom Menu Item]=[自定义菜单项]
[Developer]=[开发者]
[Experiments]=[实验性]
[Extra Settings]=[额外设置]
[General Settings]=[常规设置]
[Hitmarker Settings]=[命中标记设置]
[Host Settings]=[主机设置]
[Layout]=[布局]
[Limit.One Handed Scrap]=[上限 · 单手废料]
[Limit.Tools]=[上限 · 工具]
[Limit.Two Handed Scrap]=[上限 · 双手废料]
[Limits]=[上限]
[Lobby]=[大厅]
[Masked Mimicry]=[面具拟态]
[Menu Access]=[菜单访问]
[Message Settings]=[消息设置]
[Miscellaneous]=[杂项]
[Monster Voices]=[怪物语音]
[Nameplate]=[名牌]
[PackLoading]=[资源包加载]
[Rotation Calculator]=[转向计算]
[Slideshow]=[幻灯片]
[Slots]=[格位]
[Speaking Indicator]=[说话指示]
[Standalone]=[单机]
[Unlock]=[解锁]
[Values]=[数值]
[Voice Settings]=[语音设置]
[Weight]=[重量]
Show Images:=显示图片：
Remove corpse after death:=死后移除尸体：
Less Logs:=减少日志
Affected by ECDA mod:=受 ECDA 模组影响
Hide Menu:=隐藏菜单
Health:=生命值：
Can be damaged and killed:=可被伤害与击杀：
YES=是
NO=否
All=全部
AllEnemies=全部敌人
SomeEnemies=部分敌人
NoEnemies=无敌人
Both=两者
CurrentMoon=当前星球
Custom=自定义
CustomText=自定义文本
DailyProfit=每日收益
DaysSinceDeath=距上次死亡天数
DangerLevel=危险等级
Disable=禁用
DontChange=不修改
DoorPower=门的电量
Dotted=点线
Dungeon=地牢
East=东
Entrance=入口
End=结束
ForceDisable=强制禁用
Full=完整
Glass=玻璃
Grate=格栅
Green=绿色
Hairline=极细线
Head=头部
Heavy=重
Held=手持
Hidden=隐藏
Hide=隐藏
Home=主菜单
Hull=船体
Hybrid=混合
Immersive=沉浸
INFO=信息
Install=安装
Invis=隐形
Kilograms=千克
Large=大
Legacy=旧版
Long=长
Magenta=洋红
MainEntranceOnly=仅主入口
Mansion=宅邸
Metal=金属
MetalTile=金属瓦
Minimal=极简
Mint=薄荷绿
Never=从不
NoDrain=不耗电
NonScrap=非废料
North=北
NumberOnly=仅数字
On=开
OnlyFixes=仅修复
OnlyInverse=仅反向
OnlyRegular=仅普通
OnlyTooHigh=仅过高时
Orange=橙色
PerLevelMultiplier=每关倍率
PerPlayer=按玩家
PerPlayerWithMinimum=按玩家（含下限）
PlayerHealth=玩家生命
PlayerHealthExact=玩家生命（精确）
PlayersAlive=存活玩家
ProfitQuota=盈利配额
Purple=紫色
Rail=轨道
RegularAndInverse=普通与反向
Rubber=橡胶
Sales=销售额
ScrapLeft=剩余废料
ShipScrap=船上废料
Show=显示
Signal=信号
Small=小
SoldScrap=已售废料
SoldScrapOnly=仅已售废料
South=南
Straightened=拉直
Suit=套装
SuitAndCosmetics=套装与外观
Summary=摘要
Thiccc=较粗
Thin=细
Time=时间
Total=总计
TotalDays=总天数
TotalDeaths=总死亡
TotalQuotas=总配额
Triangle=三角
TwentyFourHour=24 小时制
Uninstall=卸载
Unlimited=无限
UpArrow=上箭头
Verbose=详细
West=西
White=白色
Wood=木材
WoodPlank=木板
Yellow=黄色
Black=黑色
Blue=蓝色
Cyan=青色
Always=总是
Arrow=箭头
AverageDailyScrap=日均废料
BarOnly=仅条形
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
$cfg = $rows | Where-Object {
    $_.objectPath -match '(?i)LethalConfig|ConfigList|ConfigMenu|SettingsMenu|ConfigEntry|ConfigItem' -and
    $_.text -notmatch $cjk
}
$obs = $cfg | Select-Object -ExpandProperty text | Select-Object -Unique

$out = New-Object System.Collections.Generic.List[string]
$out.Add('# CommonMods_CN-config-page-rest.cfg')
$out.Add('# 我的常用模组汉化补全 —— 配置页其余英文：模组名、方括号分区标题、ECDA 面板标签、YES/NO、常见枚举值')
$out.Add('# 有意不译：键盘按键名、分辨率、语言代码、字体文件名、模组简介长文本')
$out.Add('')
$done = 0; $skip = 0
foreach ($t in ($obs | Sort-Object)) {
    if (-not $map.ContainsKey($t)) { continue }
    if ($existing.ContainsKey($t.ToLowerInvariant())) { $skip++; continue }
    $out.Add($t + '=' + $map[$t])
    $existing[$t.ToLowerInvariant()] = $true
    $done++
}
$OutPath = Join-Path $RulesDir $OutFile
[IO.File]::WriteAllLines($OutPath, $out, (New-Object System.Text.UTF8Encoding($false)))
"生成: $OutPath"
"写出规则: $done 条   已存在跳过: $skip 条   词表条目: $($map.Count)"
