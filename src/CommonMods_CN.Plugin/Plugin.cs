using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace CommonMods_CN
{
    /// <summary>
    /// 纯插件形态：本 DLL 自己完成配置注册、规则部署、运行时补译与热生效，不依赖 BepInEx 预加载补丁。
    /// 目录约定（安装后）：
    ///   BepInEx\plugins\LC_Yongzi-Yz_CommonMods_CN\CommonMods_CN.dll
    ///   BepInEx\plugins\LC_Yongzi-Yz_CommonMods_CN\rules\config.cfg / config-info.cfg / hud.cfg / monitor.cfg / suits.cfg
    /// </summary>
    [BepInPlugin(Guid, "Yz_我的常用模组汉化补全", VersionInfo.Declared)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "CommonMods_CN";

        void Awake()
        {
            // 必须用插件自带的 Config（路径 = BepInEx/config/CommonMods_CN.cfg，与 GUID 同名），
            // LethalConfig 只扫描 Chainloader.PluginInfos 里各插件的 Config 属性，自建 ConfigFile 实例不会出现在配置页。
            var cfg = Config;

            // 监视器墙：LC 汉化的全局 TMP 钩子会跳过“指标状态文本”（DAY/QUOTA/PLAYERS ALIVE/SHIP SCRAP…），
            // 这里在 TMP 赋值之后再补一次，规则从本插件 rules/monitor.cfg 读取。
            MonitorText.Initialize(Logger);
            new Harmony(Guid + ".monitor").PatchAll(typeof(MonitorTextPatch));

            // 服装名：MoreSuits 直接拿贴图文件名当服装名，只能显示层替换（衣柜提示、终端 Suits 列表）
            SuitNames.Initialize(Logger);
            new Harmony(Guid + ".suit").PatchAll(typeof(SuitNamePatch));

            var eEnable = cfg.Bind(Core.SecEnable, Core.KeyEnable, true, new ConfigDescription(
                "是否启用本包的汉化补全。关闭后不装载本包任何规则（等同卸载，但不删文件）。"));

            // ── 汉化范围：只有两个开关 ──
            var eConfigPage = cfg.Bind(Core.SecScope, Core.KeyConfigPage, true, new ConfigDescription(
                "汉化模组配置页（LethalConfig 菜单）：左侧模组名、分区标题、配置项名称、说明文字与下拉选项。" +
                "改完立即生效，把配置菜单关掉再打开即可看到。"));
            var eGameInterface = cfg.Bind(Core.SecScope, Core.KeyGameInterface, true, new ConfigDescription(
                "汉化游戏内界面：飞船监视器墙、抬头显示与交互提示、终端星球目录（MOONS）与星球信息页。" +
                "改完立即生效，重开对应界面即可看到。"));

            var eAutoLimits = cfg.Bind(Core.SecPerf, Core.KeyAutoLimits, true, new ConfigDescription(
                "启动时按实际规则条数自动调高 LC_Chinese_Project 的 MaxRegexRules / MaxIgnoreCaseRules / MaxExactRules / MaxLoadedFiles，" +
                "避免本包规则被上限截断（表现为部分文本没变中文）。只升不降，不会覆盖你手工调过的大值。"));
            var eVerbose = cfg.Bind(Core.SecPerf, Core.KeyVerbose, false, new ConfigDescription(
                "在 BepInEx 控制台与日志里输出本次部署的详细信息（分类、文件、条数、上限变化），排查用。"));

            Core.Selection Snapshot()
            {
                bool on = eEnable.Value;
                return new Core.Selection
                {
                    ConfigPage = on && eConfigPage.Value,
                    GameInterface = on && eGameInterface.Value
                };
            }

            // 监视器墙的屏幕文本与服装名都由本插件自己在显示层补译，跟着“游戏界面”开关走
            MonitorText.Enabled = Snapshot().GameInterface;
            MonitorText.Reload();
            SuitNames.Enabled = Snapshot().GameInterface;
            SuitNames.Reload();

            // ══ 启动部署：插件自己把规则铺到位，再让中文包重读 ══
            LiveApply.WarnLegacyPatcher(Logger);
            string rulesDir = LiveApply.FindRulesDir();
            Core.Run(Paths.BepInExRootPath, rulesDir, eEnable.Value, Snapshot(), eAutoLimits.Value, eVerbose.Value,
                s => Logger.LogInfo(s));
            LiveApply.ReloadLethalChineseConfig(Logger);
            LiveApply.ReloadAll(Logger);

            // 配置页是按面板构建那一刻的开关状态渲染的：关掉本包后，已写进 TMP 的分区标题
            // 不会自己变回英文，看起来像"开关没生效"。这里在开关变化后主动把已渲染的标题刷一遍。
            void RefreshConfigPage()
            {
                SectionTitles.RefreshRendered();
                StartCoroutine(RefreshNextFrames());
            }

            System.Collections.IEnumerator RefreshNextFrames()
            {
                yield return null;                 // 等 LethalConfig 自己那一轮刷新写完
                SectionTitles.RefreshRendered();
                yield return new WaitForSecondsRealtime(0.35f);
                SectionTitles.RefreshRendered();
            }

            // ══ 勾选改动即时生效 ══
            void Hook<T>(ConfigEntry<T> entry)
            {
                entry.SettingChanged += (s, ev) =>
                {
                    try
                    {
                        var sel = Snapshot();
                        MonitorText.Enabled = sel.GameInterface;
                        MonitorText.Reload();
                        SuitNames.Enabled = sel.GameInterface;
                        SuitNames.Reload();
                        LiveApply.Apply(sel, eEnable.Value, Logger);
                        RefreshConfigPage();
                    }
                    catch (System.Exception e) { Logger.LogWarning("[即时生效] 失败：" + e.Message); }
                };
            }

            Hook(eEnable);
            Hook(eConfigPage);
            Hook(eGameInterface);

            // LethalConfig 的分区标题、条目名、说明与模组信息框都不经过全局文本钩子，单独接管
            SectionTitles.Initialize(Logger, key => eEnable.Value && eConfigPage.Value, eVerbose.Value);

            if (!eEnable.Value)
                Logger.LogInfo("总开关已关闭，本包规则已撤回，不生效。");
        }
    }
}
