using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;

namespace CommonMods_CN
{
    /// <summary>
    /// 部署动作 + 通知其它中文包重读规则。
    /// 纯插件形态：所有事情都在插件自己的生命周期里完成，不再依赖 BepInEx 预加载补丁。
    /// </summary>
    internal static class LiveApply
    {
        /// <summary>当前插件自己的 rules 目录（记忆化）。</summary>
        public static string FindRulesDir()
        {
            if (_rulesDir != null) return _rulesDir;
            try
            {
                string loc = typeof(LiveApply).Assembly.Location;
                string hint = string.IsNullOrEmpty(loc) ? Paths.PluginPath : Path.GetDirectoryName(loc);
                _rulesDir = Core.FindRulesDir(hint);
            }
            catch { }
            return _rulesDir;
        }

        static string _rulesDir;

        public static void ClearCache() { _rulesDir = null; }

        /// <summary>
        /// 老版本是「预加载补丁 + 配置插件」两个 DLL，升级后旧补丁可能还在 patchers 下，
        /// 它会照旧部署一套旧规则覆盖本插件的结果，这里主动提示用户清掉。
        /// </summary>
        public static void WarnLegacyPatcher(ManualLogSource log)
        {
            try
            {
                string patchers = Path.Combine(Paths.BepInExRootPath, "patchers");
                if (!Directory.Exists(patchers)) return;

                foreach (var f in Directory.GetFiles(patchers, "CommonMods_CN.Patcher.dll", SearchOption.AllDirectories))
                {
                    if (log != null)
                        log.LogWarning("[升级提示] 发现旧版预加载补丁：" + f +
                                       " —— 它会在启动时重复部署旧规则并覆盖本插件的结果。" +
                                       "本包已改为纯插件，请删除该文件所在的 CommonMods_CN 文件夹。");
                }
            }
            catch { }
        }

        /// <summary>按勾选重铺规则，并让中文包重读。返回实际写入的文件数。</summary>
        public static int Apply(Core.Selection sel, bool enable, ManualLogSource log)
        {
            string srcDir = FindRulesDir();
            var translationDirs = Core.FindTranslationDirs(Paths.BepInExRootPath, true);
            var moonDirs = Core.FindMoonDirs(Paths.BepInExRootPath, false);

            var res = Core.DeployTo(srcDir, translationDirs, moonDirs, sel, enable,
                s => { if (log != null) log.LogInfo("[部署] " + s); });

            bool ok = ReloadAll(log);
            if (log != null)
            {
                log.LogInfo("[即时生效] 写入 " + res.Files + " 份、清理 " + res.Removed + " 份；" +
                            (ok ? "已通知中文包重读规则，关掉配置菜单再打开即可看到变化。" : "未能通知中文包重读，请重启游戏后确认。"));
            }
            return res.Files;
        }

        /// <summary>让 LC_Chinese_Project 与 Wesley 运行时引擎重新读取各自目录。</summary>
        public static bool ReloadAll(ManualLogSource log)
        {
            // 顺序要紧：先重扫自定义本地化（custom-translations / custom-localization 的 cfg），
            // 再刷内置译文缓存，最后 Wesley 运行时引擎（终端星球表）。
            bool c = ReloadLethalChineseCustomLocalization(log);
            bool a = ReloadLethalChineseRules(log);
            bool b = ReloadRuntimeEngine(log);
            return a || b || c;
        }

        /// <summary>
        /// 让 LC_Chinese_Project 重新扫描自定义本地化目录。
        /// 它的 Load 只在插件 Initialize 时执行一次，之后 TranslationService.ReloadForLocaleChange
        /// 只重读 zh-CN.runtime.json，不会重扫本包刚部署的 custom-translations，所以必须显式再 Initialize 一次。
        /// </summary>
        public static bool ReloadLethalChineseCustomLocalization(ManualLogSource log)
        {
            try
            {
                var svc = FindType("V81TestChn.CustomLocalizationExtensionService");
                if (svc == null) return false;

                var init = svc.GetMethod("Initialize", BindingFlags.Static | BindingFlags.Public);
                if (init == null) return false;
                var ps = init.GetParameters();
                if (ps.Length != 2) return false;

                string pluginDir = null;
                object config = null;
                foreach (var kv in BepInEx.Bootstrap.Chainloader.PluginInfos)
                {
                    var info = kv.Value;
                    var inst = info == null ? null : info.Instance;
                    if (inst == null) continue;

                    string ns = inst.GetType().Namespace;
                    if (ns == null || !ns.StartsWith("V81TestChn", StringComparison.Ordinal)) continue;

                    var plugin = inst as BaseUnityPlugin;
                    if (plugin == null || plugin.Config == null) continue;

                    string loc = info.Location;
                    if (string.IsNullOrEmpty(loc)) loc = plugin.GetType().Assembly.Location;
                    if (string.IsNullOrEmpty(loc)) continue;

                    pluginDir = Path.GetDirectoryName(loc);
                    config = plugin.Config;
                    break;
                }

                if (pluginDir == null || config == null)
                {
                    if (log != null) log.LogWarning("[重载] 未找到 LC_Chinese_Project 插件实例，自定义本地化规则需重启游戏才会生效。");
                    return false;
                }

                init.Invoke(null, new[] { (object)pluginDir, config });
                if (log != null) log.LogInfo("[重载] 已让 LC_Chinese_Project 重新扫描自定义本地化规则。");
                WarnIfRegexDisabled(log);
                return true;
            }
            catch (Exception e)
            {
                if (log != null) log.LogWarning("[重载] 重新扫描 LC_Chinese_Project 自定义本地化失败：" + e.Message);
                return false;
            }
        }

        /// <summary>
        /// LC_Chinese_Project 的 EnableRegex 默认关闭，此时本包所有 r:/regex: 规则静默失效。
        /// 只提示，不改对方配置文件。
        /// </summary>
        static void WarnIfRegexDisabled(ManualLogSource log)
        {
            try
            {
                var svc = FindType("V81TestChn.CustomLocalizationExtensionService");
                if (svc == null) return;
                var p = svc.GetProperty("EnableRegex", BindingFlags.Static | BindingFlags.Public);
                if (p == null) return;
                object v = p.GetValue(null, null);
                if (v is bool && !(bool)v && log != null)
                    log.LogWarning("[提示] LC_Chinese_Project 的“启用自定义正则替换(EnableRegex)”是关闭状态，" +
                                   "本包的正则类规则（终端信息页、监视器墙部分文本）不会生效；" +
                                   "请在 BepInEx\\config\\Aueser.LCChineseProject.cfg 里把它改成 true。");
            }
            catch { }
        }

        /// <summary>
        /// 上限被改写后，让 LC_Chinese_Project 重新读一次自己的 cfg。
        /// 只有在它已经先于本插件加载时才有意义（此时本次会话可能仍需重进游戏）。
        /// </summary>
        public static bool ReloadLethalChineseConfig(ManualLogSource log)
        {
            try
            {
                foreach (var kv in BepInEx.Bootstrap.Chainloader.PluginInfos)
                {
                    var info = kv.Value;
                    var inst = info == null ? null : info.Instance;
                    if (inst == null) continue;

                    string ns = inst.GetType().Namespace;
                    if (ns == null || !ns.StartsWith("V81TestChn", StringComparison.Ordinal)) continue;

                    var plugin = inst as BaseUnityPlugin;
                    if (plugin == null || plugin.Config == null) continue;

                    plugin.Config.Reload();
                    if (log != null) log.LogInfo("[重载] 已让 LC_Chinese_Project 重新读取配置文件（上限调整）。");
                    return true;
                }
            }
            catch (Exception e)
            {
                if (log != null) log.LogWarning("[重载] 重新读取 LC_Chinese_Project 配置失败：" + e.Message);
            }
            return false;
        }

        static bool ReloadLethalChineseRules(ManualLogSource log)
        {
            try
            {
                var type = FindType("V81TestChn.TranslationService");
                if (type == null) return false;
                var m = type.GetMethod("ReloadForLocaleChange", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                if (m == null) return false;
                m.Invoke(null, null);
                if (log != null) log.LogInfo("[重载] 已通知 LC_Chinese_Project 重读规则。");
                return true;
            }
            catch (Exception e)
            {
                if (log != null) log.LogWarning("[重载] 调用 LC_Chinese_Project 重读失败：" + e.Message);
                return false;
            }
        }

        static bool ReloadRuntimeEngine(ManualLogSource log)
        {
            try
            {
                var type = FindType("V81RuntimeRegexPatcher.RuntimeTextEngine");
                if (type == null) return false;
                var m = type.GetMethod("Load", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (m == null) return false;
                var ps = m.GetParameters();
                object arg = ps.Length == 1 && ps[0].ParameterType == typeof(string)
                    ? (object)Paths.ConfigPath
                    : null;
                if (ps.Length == 1 && arg == null) return false;
                m.Invoke(null, ps.Length == 0 ? null : new[] { arg });
                if (log != null) log.LogInfo("[重载] 已通知 Wesley 运行时引擎重读（含终端星球表）。");
                return true;
            }
            catch (Exception e)
            {
                if (log != null) log.LogWarning("[重载] 调用 Wesley 运行时引擎失败：" + e.Message);
                return false;
            }
        }

        static Type FindType(string fullName)
        {
            try
            {
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    Type t = null;
                    try { t = asm.GetType(fullName, false); } catch { }
                    if (t != null) return t;
                }
            }
            catch { }
            return null;
        }
    }
}
