using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace CommonMods_CN
{
    /// <summary>
    /// 本包的全部逻辑：读取自身配置、按范围部署规则文件、按规则条数回调 LC_Chinese_Project 的上限。
    /// 在 BepInEx 预加载阶段（插件加载之前）执行，因此 LC_Chinese_Project 启动读目录时看到的已经是本次要生效的规则。
    /// </summary>
    public static class Core
    {
        public const string Version = "0.0.2";
        public const string DeployPrefix = "CommonMods_CN-";

        public const string SecEnable = "01 总开关";
        public const string SecScope = "02 汉化范围";
        public const string SecPerf = "03 性能";

        public const string KeyEnable = "EnableFullLocalization";
        public const string KeyScope = "Scope";
        public const string KeyAutoLimits = "AutoRaiseLimits";
        public const string KeyVerbose = "VerboseLog";

        const string DefaultConfigText =
@"## 我的常用模组汉化补全（CommonMods_CN）v0.0.2
## 本文件由 CommonMods_CN 生成，改完需要重启游戏生效。
## 由 AI 生成，人工核验。

[01 总开关]

## 是否启用本包的汉化补全。关闭后不加载本包任何规则，等同于卸载（但不会删除文件）。
## 注意：补全会让游戏内每一段文本多走一次查表/正则，规则越多开销越大；低配机器若出现刷新卡顿，可关闭本项或把下面范围改成“仅废料与敌人”。
## 修改后需要重启游戏生效。
# Setting type: Boolean
# Default value: true
EnableFullLocalization = true

[02 汉化范围]

## 决定部署哪些分类的规则，可直接减轻汉化带来的卡顿：
##   全部          = 废料 + 敌人 + 界面提示 + 配置页（默认，覆盖最全）
##   仅废料与敌人   = 只加载物品/废料名与怪物名，规则最少、最省性能
##   仅界面与提示   = 加载 HUD、监控墙、提示，跳过最占条数的配置页
##   关闭          = 不加载任何规则
## 修改后需要重启游戏生效。
# Setting type: String
# Default value: 全部
Scope = 全部

[03 性能]

## 启动时按实际规则条数自动调高 LC_Chinese_Project 的 MaxRegexRules / MaxIgnoreCaseRules / MaxExactRules / MaxLoadedFiles，
## 避免本包规则被上限截断（表现为部分文本没变中文）。只升不降，不会覆盖你手工调过的大值。
# Setting type: Boolean
# Default value: true
AutoRaiseLimits = true

## 在 BepInEx 控制台/日志里输出本次部署的详细信息（分类、文件、条数、上限变化）。
# Setting type: Boolean
# Default value: false
VerboseLog = false
";

        public static int Run(string bepInExRoot, string rulesDir, Action<string> log)
        {
            if (log == null) log = _ => { };

            string configPath = Path.Combine(bepInExRoot, "config", "CommonMods_CN.cfg");
            if (!File.Exists(configPath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(configPath));
                File.WriteAllText(configPath, DefaultConfigText, new UTF8Encoding(false));
                log("已生成默认配置：" + configPath);
            }

            var ini = IniFile.Load(configPath);
            bool enabled = ini.GetBool(SecEnable, KeyEnable, true);
            bool autoLimits = ini.GetBool(SecPerf, KeyAutoLimits, true);
            bool verbose = ini.GetBool(SecPerf, KeyVerbose, false);
            string scopeRaw = ini.Get(SecScope, KeyScope, "全部");

            var categories = ResolveScope(scopeRaw, log);
            log(string.Format("版本 {0}｜启用={1}｜范围={2}（{3}）", Version, enabled,
                scopeRaw, categories.Count == 0 ? "无分类" : string.Join("+", categories)));

            string targetDir = Path.Combine(bepInExRoot, "config", "V81TestChn", "custom-translations");
            Directory.CreateDirectory(targetDir);

            // 先清掉本包上次部署的文件（只删自己前缀，不碰别人的规则）
            int removed = 0;
            foreach (var f in Directory.GetFiles(targetDir, DeployPrefix + "*.cfg"))
            {
                try { File.Delete(f); removed++; } catch (Exception e) { log("删除失败：" + f + " " + e.Message); }
            }
            if (removed > 0 && verbose) log("清理旧部署文件 " + removed + " 个");

            int deployed = 0;
            if (enabled)
            {
                foreach (var cat in categories)
                {
                    string catDir = Path.Combine(rulesDir, cat);
                    if (!Directory.Exists(catDir))
                    {
                        if (verbose) log("分类目录不存在，跳过：" + cat);
                        continue;
                    }
                    foreach (var src in Directory.GetFiles(catDir, "*.cfg").OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
                    {
                        string dst = Path.Combine(targetDir, Path.GetFileName(src));
                        File.Copy(src, dst, true);
                        deployed++;
                        if (verbose) log("部署：" + cat + "/" + Path.GetFileName(src));
                    }
                }
            }
            log("已部署规则文件 " + deployed + " 个到 config/V81TestChn/custom-translations");
            if (enabled && deployed == 0)
                log("提示：当前范围下各分类暂无规则文件，本包本次不生效。可在 BepInEx/config/CommonMods_CN.cfg 把 Scope 改成“全部”恢复。");

            var counts = CountRules(targetDir, DeployPrefix);
            log(string.Format("本包生效规则：精确 {0} / 忽略大小写 {1} / 正则 {2}，合计 {3} 条",
                counts.Exact, counts.IgnoreCase, counts.Regex, counts.Total));

            if (autoLimits)
                RaiseLimits(bepInExRoot, counts, log);
            else if (verbose)
                log("已关闭自动调整上限");

            return deployed;
        }

        static List<string> ResolveScope(string raw, Action<string> log)
        {
            string s = (raw ?? "").Trim().ToLowerInvariant().Replace(" ", "");
            var all = new List<string> { "scrap", "enemies", "hud", "config" };
            if (s == "" || s == "全部" || s == "all" || s == "full") return all;
            if (s.Contains("废料") || s.Contains("敌人") || s == "scrap" || s == "enemies" || s == "scrapandenemies")
                return new List<string> { "scrap", "enemies" };
            if (s.Contains("界面") || s.Contains("提示") || s == "hud" || s == "hudonly")
                return new List<string> { "hud" };
            if (s.Contains("关闭") || s == "off" || s == "none" || s == "false")
                return new List<string>();

            log("范围写法无法识别（" + raw + "），已按“全部”处理。可填：全部 / 仅废料与敌人 / 仅界面与提示 / 关闭");
            return all;
        }

        public class RuleCounts
        {
            public int Exact;
            public int IgnoreCase;
            public int Regex;
            public int Style;
            public int Files;
            public int Total { get { return Exact + IgnoreCase + Regex + Style; } }
        }

        /// <summary>统计目录内的规则条数；filterPrefix 为空表示统计全部 cfg。</summary>
        public static RuleCounts CountRules(string dir, string filterPrefix)
        {
            var c = new RuleCounts();
            if (!Directory.Exists(dir)) return c;
            foreach (var file in Directory.GetFiles(dir, "*.cfg", SearchOption.AllDirectories))
            {
                if (!string.IsNullOrEmpty(filterPrefix) &&
                    !Path.GetFileName(file).StartsWith(filterPrefix, StringComparison.OrdinalIgnoreCase))
                    continue;
                c.Files++;
                foreach (var line in SafeReadLines(file))
                {
                    string t = line.Trim();
                    if (t.Length == 0 || t[0] == '#') continue;
                    if (t.IndexOf('=') < 0) continue;
                    if (t.StartsWith("style:", StringComparison.OrdinalIgnoreCase)) c.Style++;
                    else if (t.StartsWith("regex:", StringComparison.OrdinalIgnoreCase) ||
                             t.StartsWith("r:", StringComparison.OrdinalIgnoreCase)) c.Regex++;
                    else if (t.StartsWith("ignorecase:", StringComparison.OrdinalIgnoreCase) ||
                             t.StartsWith("i:", StringComparison.OrdinalIgnoreCase)) c.IgnoreCase++;
                    else c.Exact++;
                }
            }
            return c;
        }

        static string[] SafeReadLines(string path)
        {
            try { return File.ReadAllLines(path); }
            catch { return new string[0]; }
        }

        static void RaiseLimits(string bepInExRoot, RuleCounts mine, Action<string> log)
        {
            string lcCfg = Path.Combine(bepInExRoot, "config", "Aueser.LCChineseProject.cfg");
            if (!File.Exists(lcCfg))
            {
                log("未找到 Aueser.LCChineseProject.cfg，跳过自动调整上限");
                return;
            }

            // 当前目录里所有规则的合计（含本包 + 其他来源），上限要覆盖它们
            string targetDir = Path.Combine(bepInExRoot, "config", "V81TestChn", "custom-translations");
            string locDir = Path.Combine(bepInExRoot, "config", "V81TestChn", "custom-localization");
            var t1 = CountRules(targetDir, null);
            var t2 = CountRules(locDir, null);
            int filesAll = t1.Files + t2.Files;
            int exactAll = t1.Exact + t2.Exact;
            int icAll = t1.IgnoreCase + t2.IgnoreCase;
            int rxAll = t1.Regex + t2.Regex;

            var lines = File.ReadAllLines(lcCfg);
            bool changed = false;
            var report = new List<string>();
            var rx = new Regex(@"^(\s*)(MaxExactRules|MaxIgnoreCaseRules|MaxRegexRules|MaxLoadedFiles)(\s*=\s*)(\d+)(\s*)$",
                               RegexOptions.CultureInvariant);

            for (int i = 0; i < lines.Length; i++)
            {
                var m = rx.Match(lines[i]);
                if (!m.Success) continue;
                string key = m.Groups[2].Value;
                int cur = int.Parse(m.Groups[4].Value, CultureInfo.InvariantCulture);
                int need, margin;
                switch (key)
                {
                    case "MaxExactRules": need = exactAll; margin = 256; break;
                    case "MaxIgnoreCaseRules": need = icAll; margin = 256; break;
                    case "MaxRegexRules": need = rxAll; margin = 64; break;
                    default: need = filesAll; margin = 8; break;
                }
                if (need <= cur) { report.Add(string.Format("{0} 保持 {1}（需要 {2}）", key, cur, need)); continue; }
                int want = need + margin;
                lines[i] = m.Groups[1].Value + key + m.Groups[3].Value + want.ToString(CultureInfo.InvariantCulture) + m.Groups[5].Value;
                report.Add(string.Format("{0} {1} -> {2}（需要 {3}）", key, cur, want, need));
                changed = true;
            }

            if (changed)
            {
                try { File.WriteAllLines(lcCfg, lines); }
                catch (Exception e) { log("写入 Aueser.LCChineseProject.cfg 失败：" + e.Message); return; }
            }
            foreach (var r in report) log("上限：" + r);
        }

        /// <summary>极简 INI：节 + 键值，容忍 ## 注释与 # Setting type 行。</summary>
        public class IniFile
        {
            readonly Dictionary<string, Dictionary<string, string>> _data =
                new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

            public static IniFile Load(string path)
            {
                var ini = new IniFile();
                string section = "";
                foreach (var raw in File.ReadAllLines(path))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line[0] == '#' || line[0] == ';') continue;
                    if (line[0] == '[' && line[line.Length - 1] == ']')
                    {
                        section = line.Substring(1, line.Length - 2).Trim();
                        continue;
                    }
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim();
                    string v = line.Substring(eq + 1).Trim();
                    ini.Set(section, k, v);
                }
                return ini;
            }

            void Set(string section, string key, string value)
            {
                if (!_data.TryGetValue(section, out var d))
                {
                    d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    _data[section] = d;
                }
                d[key] = value;
            }

            public string Get(string section, string key, string fallback)
            {
                if (_data.TryGetValue(section, out var d) && d.TryGetValue(key, out var v) && v.Length > 0)
                    return v;
                return fallback;
            }

            public bool GetBool(string section, string key, bool fallback)
            {
                string v = Get(section, key, null);
                if (v == null) return fallback;
                v = v.Trim().ToLowerInvariant();
                return v == "true" || v == "1" || v == "yes" || v == "on" || v == "是" || v == "开" || v == "启用";
            }
        }
    }
}
