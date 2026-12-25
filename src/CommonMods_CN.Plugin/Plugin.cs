using System.IO;
using BepInEx;
using BepInEx.Configuration;

namespace CommonMods_CN
{
    /// <summary>
    /// 只负责"把 3 个配置项挂到 BepInEx 配置体系"（LethalConfig 会自动生成菜单）。
    /// 真正的部署由同包的 patcher 在下次启动、插件加载之前完成。
    /// </summary>
    [BepInPlugin(Guid, "Yz_我的常用模组汉化补全", Core.Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "CommonMods_CN";

        void Awake()
        {
            // 必须用插件自带的 Config（路径 = BepInEx/config/CommonMods_CN.cfg，与 GUID 同名），
            // LethalConfig 只扫描 Chainloader.PluginInfos 里各插件的 Config 属性，自建 ConfigFile 实例不会出现在配置页。
            var cfg = Config;

            var eEnable = cfg.Bind(Core.SecEnable, Core.KeyEnable, true, new ConfigDescription(
                "是否启用本包的汉化补全。关闭后不加载本包任何规则（等同卸载，但不删文件）。" +
                "补全会让游戏里每一段文本多走一次查表/正则，规则越多开销越大；低配机器若出现刷新卡顿，可关闭本项或把下面范围改成“仅废料与敌人”。修改后需要重启游戏生效。"));

            var eScope = cfg.Bind(Core.SecScope, Core.KeyScope, "全部", new ConfigDescription(
                "决定部署哪些分类，可直接减轻汉化带来的卡顿：全部＝废料+敌人+界面提示+配置页（覆盖最全）；" +
                "仅废料与敌人＝只加载物品/废料名与怪物名，规则最少最省性能；仅界面与提示＝加载 HUD、监控墙、提示，跳过最占条数的配置页；关闭＝不加载任何规则。修改后需要重启游戏生效。",
                new AcceptableValueList<string>("全部", "仅废料与敌人", "仅界面与提示", "关闭")));

            cfg.Bind(Core.SecPerf, Core.KeyAutoLimits, true, new ConfigDescription(
                "启动时按实际规则条数自动调高 LC_Chinese_Project 的 MaxRegexRules / MaxIgnoreCaseRules / MaxExactRules / MaxLoadedFiles，" +
                "避免本包规则被上限截断（表现为部分文本没变中文）。只升不降，不会覆盖你手工调过的大值。"));

            cfg.Bind(Core.SecPerf, Core.KeyVerbose, false, new ConfigDescription(
                "在 BepInEx 控制台与日志里输出本次部署的详细信息（分类、文件、条数、上限变化），排查用。"));

            // 自检：预加载补丁是否已把规则部署到位
            string deployedDir = Path.Combine(Paths.ConfigPath, "V81TestChn", "custom-translations");
            int deployed = Directory.Exists(deployedDir)
                ? Directory.GetFiles(deployedDir, Core.DeployPrefix + "*.cfg").Length : 0;
            bool scopeOff = (eScope.Value ?? "").Trim().Contains("关闭");

            if (!eEnable.Value)
                Logger.LogInfo("总开关已关闭，本次不加载本包规则。");
            else if (scopeOff)
                Logger.LogInfo("范围设为“关闭”，本次不加载本包规则。");
            else if (deployed == 0)
                Logger.LogWarning("未发现已部署的规则文件（config/V81TestChn/custom-translations/CommonMods_CN-*.cfg）。" +
                                  "请确认 BepInEx/patchers/CommonMods_CN/CommonMods_CN.Patcher.dll 存在，并查看 LogOutput.log 中 [CommonMods_CN] 开头的日志。");
            else
                Logger.LogInfo("本次已部署规则文件 " + deployed + " 个，补全生效。");
        }
    }
}
