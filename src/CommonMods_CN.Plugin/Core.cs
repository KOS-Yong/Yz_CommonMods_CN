using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace CommonMods_CN
{
    /// <summary>
    /// 本包的纯逻辑层：定位部署目录、按勾选铺规则、统计条数、回调 LC_Chinese_Project 的上限。
    /// 不引用 BepInEx 类型，路径全部由插件侧传入，方便离线自检直接跑。
    /// </summary>
    public static class Core
    {
        /// <summary>
        /// 版本号：由 csproj 在构建时从 CommonMods_CN\manifest.json 读出并注入（VersionInfo.Declared），
        /// 不在这里硬编码，避免跟发布包对不上；只保留这一个转发入口。
        /// </summary>
        public static string Version
        {
            get { return VersionInfo.Declared; }
        }

        /// <summary>规则部署到的子目录名（在各翻译目录下创建），文件名不带模组前缀，靠目录区分归属。</summary>
        public const string DeployDirName = "CommonMods_CN";

        /// <summary>
        /// 部署型规则文件：按类型放在 rules 根下，直接铺到各翻译目录。
        /// 配置页因单份超过框架的单文件上限（MaxConfigFileBytes）被整份跳过，拆成两份：
        /// config.cfg（配置项名称）+ config-info.cfg（说明、模组名、分区、下拉值等）。
        /// </summary>
        public static readonly string[] DeployFiles = { "config.cfg", "config-info.cfg", "hud.cfg" };

        /// <summary>插件自己读取、不部署的规则文件。</summary>
        public const string MonitorFile = "monitor.cfg";
        public const string SuitFile = "suits.cfg";

        public const string SecEnable = "01 Overall";
        public const string SecScope = "02 Localization";
        public const string SecPerf = "03 Performance";

        public const string KeyEnable = "EnableFullLocalization";
        public const string KeyScope = "Scope";              // 旧版下拉框，仅用于兼容读取
        public const string KeyConfigPage = "LocalizeConfigPage";
        public const string KeyGameInterface = "LocalizeGameInterface";
        public const string KeyAutoLimits = "AutoRaiseLimits";
        public const string KeyVerbose = "VerboseLog";

        /// <summary>汉化范围：只有两个开关。</summary>
        public sealed class Selection
        {
            public bool ConfigPage = true;      // 模组配置页（config/*、enums、mod-names）
            public bool GameInterface = true;   // 游戏界面（监视器墙、界面提示、终端星球与信息页）

            public Selection Clone()
            {
                return (Selection)MemberwiseClone();
            }
        }

        /// <summary>某个规则文件在当前勾选下是否应该部署。</summary>
        public static bool AllowFile(string fileName, Selection s)
        {
            if (s == null) s = new Selection();
            string n = (fileName ?? "").ToLowerInvariant();
            if (n == "config.cfg" || n == "config-info.cfg") return s.ConfigPage;   // 模组配置页：模组名、分区、条目名、说明、选项值/枚举
            if (n == "hud.cfg") return s.GameInterface;   // 游戏界面：监控墙兜底、加入提示、交互提示、HUD 帮助
            return true;
        }

        public sealed class DeployResult
        {
            public int Files;
            public int MoonFiles;
            public int Removed;
        }

        /// <summary>
        /// 把 rules 根下的规则文件铺到各翻译目录的 CommonMods_CN 子目录；
        /// 先清掉自己子目录里的旧文件，顺带清掉早期版本铺在目录根的 CommonMods_CN-*.cfg。
        /// </summary>
        public static DeployResult DeployTo(
            string rulesDir,
            IList<string> translationDirs,
            IList<string> moonDirs,
            Selection sel,
            bool enabled,
            Action<string> verboseLog)
        {
            var r = new DeployResult();
            if (verboseLog == null) verboseLog = _ => { };

            foreach (var dir in AllDirs(translationDirs, moonDirs))
            {
                if (!Directory.Exists(dir)) continue;
                var mine = Path.Combine(dir, DeployDirName);
                if (Directory.Exists(mine))
                {
                    foreach (var f in Directory.GetFiles(mine, "*.cfg"))
                    {
                        try { File.Delete(f); r.Removed++; }
                        catch (Exception e) { verboseLog("删除失败：" + f + " " + e.Message); }
                    }
                }
                foreach (var f in Directory.GetFiles(dir, "CommonMods_CN-*.cfg"))
                {
                    try { File.Delete(f); r.Removed++; }
                    catch (Exception e) { verboseLog("删除失败：" + f + " " + e.Message); }
                }
            }

            if (!enabled) return r;
            if (string.IsNullOrEmpty(rulesDir) || !Directory.Exists(rulesDir))
            {
                verboseLog("找不到规则源目录：" + rulesDir);
                return r;
            }

            foreach (var name in DeployFiles)
            {
                var src = Path.Combine(rulesDir, name);
                if (!File.Exists(src)) { verboseLog("规则文件缺失：" + name); continue; }
                if (!AllowFile(name, sel)) { verboseLog("未勾选，跳过：" + name); continue; }

                int written = 0;
                foreach (var dir in translationDirs)
                {
                    if (!Directory.Exists(dir)) continue;
                    try
                    {
                        var mine = Path.Combine(dir, DeployDirName);
                        Directory.CreateDirectory(mine);
                        File.Copy(src, Path.Combine(mine, name), true);
                        written++;
                        r.Files++;
                    }
                    catch (Exception e) { verboseLog("部署失败：" + name + " → " + dir + "：" + e.Message); }
                }
                if (written == 0) verboseLog("没有可用的目标目录，跳过：" + name);
                else verboseLog("部署：" + name);
            }
            return r;
        }

        static IEnumerable<string> AllDirs(IList<string> a, IList<string> b)
        {
            foreach (var d in a) if (!string.IsNullOrEmpty(d)) yield return d;
            foreach (var d in b) if (!string.IsNullOrEmpty(d)) yield return d;
        }

        /// <summary>config\*\custom-translations（即各类语言包的翻译规则目录）。</summary>
        public static List<string> FindTranslationDirs(string bepInExRoot, bool createIfMissing)
        {
            var list = new List<string>();
            string configRoot = Path.Combine(bepInExRoot, "config");
            try
            {
                if (Directory.Exists(configRoot))
                {
                    foreach (var lang in Directory.GetDirectories(configRoot))
                    {
                        var ct = Path.Combine(lang, "custom-translations");
                        if (Directory.Exists(ct)) list.Add(ct);
                    }
                }
                if (list.Count == 0 && createIfMissing)
                {
                    var guess = Path.Combine(configRoot, "V81TestChn", "custom-translations");
                    Directory.CreateDirectory(guess);
                    list.Add(guess);
                }
            }
            catch { }
            return list;
        }

        /// <summary>config\*\custom-localization\CommonMods_CN（Wesley 运行时引擎递归读取的位置）。</summary>
        public static List<string> FindMoonDirs(string bepInExRoot, bool createIfMissing)
        {
            var list = new List<string>();
            string configRoot = Path.Combine(bepInExRoot, "config");
            try
            {
                if (Directory.Exists(configRoot))
                {
                    foreach (var lang in Directory.GetDirectories(configRoot))
                    {
                        var cl = Path.Combine(lang, "custom-localization");
                        if (!Directory.Exists(cl)) continue;
                        var mine = Path.Combine(cl, "CommonMods_CN");
                        if (createIfMissing) Directory.CreateDirectory(mine);
                        list.Add(mine);
                    }
                }
                if (list.Count == 0 && createIfMissing)
                {
                    var guess = Path.Combine(configRoot, "V81TestChn", "custom-localization", "CommonMods_CN");
                    Directory.CreateDirectory(guess);
                    list.Add(guess);
                }
            }
            catch { }
            return list;
        }

        /// <summary>
        /// 从提示目录向上找 BepInEx 根，再在其下定位含 CommonMods_CN-*.cfg 的 rules 目录。
        /// 兼容手动解压、r2modman、旧 patchers 布局等不同深度。
        /// </summary>
        public static string FindRulesDir(string hintDir)
        {
            try
            {
                if (!string.IsNullOrEmpty(hintDir))
                {
                    var d = new DirectoryInfo(hintDir);
                    while (d != null)
                    {
                        var direct = Path.Combine(d.FullName, "rules");
                        if (HasPackRules(direct)) return direct;
                        if (string.Equals(d.Name, "BepInEx", StringComparison.OrdinalIgnoreCase)) break;
                        d = d.Parent;
                    }

                    // 已到 BepInEx 根：全盘搜一次
                    var root = FindBepInExRoot(hintDir);
                    if (root != null)
                    {
                        foreach (var cand in Directory.GetDirectories(root, "rules", SearchOption.AllDirectories))
                        {
                            if (HasPackRules(cand)) return cand;
                        }
                    }
                }
            }
            catch { }
            return null;
        }

        static bool HasPackRules(string dir)
        {
            try
            {
                return Directory.Exists(dir) &&
                       (File.Exists(Path.Combine(dir, "config.cfg")) ||
                        File.Exists(Path.Combine(dir, "hud.cfg")) ||
                        File.Exists(Path.Combine(dir, "monitor.cfg")));
            }
            catch { return false; }
        }

        public static string FindBepInExRoot(string startDir)
        {
            try
            {
                var dir = new DirectoryInfo(startDir);
                while (dir != null)
                {
                    if (string.Equals(dir.Name, "BepInEx", StringComparison.OrdinalIgnoreCase)) return dir.FullName;
                    dir = dir.Parent;
                }
            }
            catch { }
            return null;
        }

        /// <summary>一次完整的启动部署：定位目录 → 铺规则 → 统计 → 调整上限。</summary>
        public static DeployResult Run(
            string bepInExRoot,
            string rulesDir,
            bool enabled,
            Selection sel,
            bool autoLimits,
            bool verbose,
            Action<string> log)
        {
            if (log == null) log = _ => { };
            if (sel == null) sel = new Selection();

            var translationDirs = FindTranslationDirs(bepInExRoot, true);
            // 终端星球名与格式一律交给原汉化包，本包不再自建星球表；
            // 这里仍保留旧目录用于清掉早期版本部署过的 CommonMods_CN-terminal-moons.cfg，且不再创建空目录。
            var moonDirs = FindMoonDirs(bepInExRoot, false);

            log(string.Format(
                "版本 {0}｜启用={1}｜汉化范围：模组配置页={2}｜游戏界面={3}",
                Version, enabled, OnOff(sel.ConfigPage), OnOff(sel.GameInterface)));
            log("规则目录：" + (rulesDir ?? "(未找到)"));

            var res = DeployTo(rulesDir, translationDirs, moonDirs, sel, enabled,
                verbose ? log : (Action<string>)(_ => { }));

            if (res.Removed > 0 && verbose) log("清理旧部署文件 " + res.Removed + " 个");
            log("已部署规则文件 " + res.Files + " 个到 custom-translations/" + DeployDirName);
            if (enabled && res.Files == 0)
                log("提示：[02 汉化范围] 里所有分类都未勾选，或规则目录缺失，本包本次不生效。");

            var counts = new RuleCounts();
            foreach (var dir in translationDirs)
            {
                var mine = Path.Combine(dir, DeployDirName);
                if (Directory.Exists(mine)) counts.Add(CountRules(mine, null));
            }
            log(string.Format("本包生效规则：精确 {0} / 忽略大小写 {1} / 正则 {2}，合计 {3} 条",
                counts.Exact, counts.IgnoreCase, counts.Regex, counts.Total));

            if (autoLimits)
            {
                var all = new RuleCounts();
                foreach (var dir in translationDirs) all.Add(CountRules(dir, null));
                foreach (var dir in moonDirs) all.Add(CountRules(dir, null));
                RaiseLimits(bepInExRoot, all, log);
            }
            else if (verbose)
            {
                log("已关闭自动调整上限");
            }

            return res;
        }

        static string OnOff(bool v) { return v ? "开" : "关"; }

        public class RuleCounts
        {
            public int Exact;
            public int IgnoreCase;
            public int Regex;
            public int Style;
            public int Files;
            /// <summary>目录内单个规则文件的最大字节数（框架按文件大小判定是否整份跳过）。</summary>
            public int MaxFileBytes;
            public int Total { get { return Exact + IgnoreCase + Regex + Style; } }

            public void Add(RuleCounts o)
            {
                if (o == null) return;
                Exact += o.Exact; IgnoreCase += o.IgnoreCase; Regex += o.Regex;
                Style += o.Style; Files += o.Files;
                if (o.MaxFileBytes > MaxFileBytes) MaxFileBytes = o.MaxFileBytes;
            }
        }

        /// <summary>统计目录内的规则条数；filterPrefix 为空表示统计全部 cfg。</summary>
        public static RuleCounts CountRules(string dir, string filterPrefix)
        {
            var c = new RuleCounts();
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return c;
            foreach (var file in Directory.GetFiles(dir, "*.cfg", SearchOption.AllDirectories))
            {
                if (!string.IsNullOrEmpty(filterPrefix) &&
                    !Path.GetFileName(file).StartsWith(filterPrefix, StringComparison.OrdinalIgnoreCase))
                    continue;
                c.Files++;
                try
                {
                    int len = (int)new FileInfo(file).Length;
                    if (len > c.MaxFileBytes) c.MaxFileBytes = len;
                }
                catch { }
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

        static void RaiseLimits(string bepInExRoot, RuleCounts all, Action<string> log)
        {
            string lcCfg = Path.Combine(bepInExRoot, "config", "Aueser.LCChineseProject.cfg");
            if (!File.Exists(lcCfg))
            {
                log("未找到 Aueser.LCChineseProject.cfg，跳过自动调整上限");
                return;
            }

            var lines = File.ReadAllLines(lcCfg);
            bool changed = false;
            var report = new List<string>();
            var rx = new Regex(@"^(\s*)(MaxExactRules|MaxIgnoreCaseRules|MaxRegexRules|MaxLoadedFiles|MaxConfigFileBytes)(\s*=\s*)(\d+)(\s*)$",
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
                    case "MaxExactRules": need = all.Exact; margin = 256; break;
                    case "MaxIgnoreCaseRules": need = all.IgnoreCase; margin = 256; break;
                    case "MaxRegexRules": need = all.Regex; margin = 64; break;
                    case "MaxConfigFileBytes": need = all.MaxFileBytes; margin = 131072; break;
                    default: need = all.Files; margin = 8; break;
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
    }
}
