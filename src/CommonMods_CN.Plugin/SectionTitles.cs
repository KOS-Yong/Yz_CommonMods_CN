using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace CommonMods_CN
{
    /// <summary>
    /// LethalConfig 配置页里有两类文本是它自己直接写进 TMP 的，LC_Chinese_Project 的规则表够不着：
    ///   1) 分区标题（SectionHeader.SetSectionName 拼 "[名称]"）
    ///   2) 每个条目左侧的名称（ModConfigController.SetConfigItem 写 nameTextComponent）
    /// 所以这里直接挂钩这两个方法与右侧说明文本，用本包 config-*.cfg 的译名表覆盖。
    /// 受「本地化配置页面」开关控制，关闭时不干预。
    /// </summary>
    internal static class SectionTitles
    {
        static readonly Dictionary<string, string> NameMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        static readonly Dictionary<string, string> SectionMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        static ManualLogSource _log;
        // 按分类判断是否生效：mod-names / sections / entries / descriptions
        static Func<string, bool> _allowed = _ => true;
        static bool _patched;
        static int _hits;
        static int _warns;
        static bool _verbose;

        public static void Initialize(ManualLogSource log, Func<string, bool> allowed, bool verbose = false)
        {
            _log = log;
            _allowed = allowed ?? (_ => true);
            _verbose = verbose;
            LoadMaps();
            if (!TryPatch())
            {
                AppDomain.CurrentDomain.AssemblyLoad += (s, e) =>
                {
                    if (!_patched) TryPatch();
                };
            }
        }

        static void LoadMaps()
        {
            NameMap.Clear();
            SectionMap.Clear();
            try
            {
                string root = LiveApply.FindRulesDir();
                string file = string.IsNullOrEmpty(root) ? null : Path.Combine(root, "config.cfg");
                if (string.IsNullOrEmpty(file) || !File.Exists(file))
                {
                    _log?.LogWarning("[配置页标题] 找不到 rules/config.cfg，配置页文本不会汉化。");
                    return;
                }

                foreach (var raw in File.ReadAllLines(file))
                {
                    var line = raw.Trim();
                    if (line.Length == 0 || line[0] == '#' || line[0] == '/') continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;

                    var key = line.Substring(0, eq).Trim();
                    var val = line.Substring(eq + 1).Trim();
                    if (key.StartsWith("regex:", StringComparison.OrdinalIgnoreCase) ||
                        key.StartsWith("r:", StringComparison.OrdinalIgnoreCase)) continue;
                    if (key.StartsWith("ignorecase:", StringComparison.OrdinalIgnoreCase) ||
                        key.StartsWith("i:", StringComparison.OrdinalIgnoreCase))
                        key = key.Substring(key.IndexOf(':') + 1).Trim();
                    if (key.Length == 0 || val.Length == 0) continue;

                    // 分区标题的键带方括号（[01 Overall]），其余是条目名 / 说明 / 选项值
                    var map = key.Length > 2 && key[0] == '[' && key[key.Length - 1] == ']' ? SectionMap : NameMap;
                    if (!map.ContainsKey(key)) map[key] = val;
                }

                _log?.LogInfo("[配置页标题] 已载入条目名 " + NameMap.Count + " 条、分区标题 " + SectionMap.Count + " 条。");
            }
            catch (Exception e)
            {
                _log?.LogWarning("[配置页标题] 载入译名失败：" + e.Message);
            }
        }

        static string Translate(Dictionary<string, string> map, string source)
        {
            if (string.IsNullOrEmpty(source)) return null;
            string v;
            if (map.TryGetValue(source, out v)) return v;

            // LethalConfig 会给"改过值"的条目名加 "* " 前缀
            if (source.Length > 2 && source[0] == '*' && source[1] == ' ')
            {
                var inner = source.Substring(2).Trim();
                if (map.TryGetValue(inner, out v)) return "* " + v;
            }
            // 反向：规则里是带星号写的
            if (map.TryGetValue("* " + source, out v)) return v;
            return null;
        }

        static Type FindType(string fullName)
        {
            return AppDomain.CurrentDomain.GetAssemblies()
                .Select(a =>
                {
                    try { return a.GetType(fullName, false); }
                    catch { return null; }
                })
                .FirstOrDefault(t => t != null);
        }

        static bool TryPatch()
        {
            try
            {
                var sectionType = FindType("LethalConfig.MonoBehaviours.SectionHeader");
                var ctrlType = FindType("LethalConfig.MonoBehaviours.Components.ModConfigController");
                var infoType = FindType("LethalConfig.MonoBehaviours.ModInfoBox");
                if (sectionType == null || ctrlType == null) return false;

                var harmony = new Harmony("CommonMods_CN.config-page-titles");
                var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

                var setSection = sectionType.GetMethod("SetSectionName", flags, null, new[] { typeof(string) }, null);
                var setItem = ctrlType.GetMethod("SetConfigItem", flags);
                if (setSection == null || setItem == null) return false;

                harmony.Patch(setSection, postfix: new HarmonyMethod(Get("SectionPostfix")));
                harmony.Patch(setItem, postfix: new HarmonyMethod(Get("ItemPostfix")));
                if (infoType != null)
                {
                    var setModInfo = infoType.GetMethod("SetModInfo", flags);
                    if (setModInfo != null)
                        harmony.Patch(setModInfo, postfix: new HarmonyMethod(Get("ModInfoPostfix")));
                }

                // 右侧「配置项说明」框：一条 TMP 文本里含 标题（条目名）/ 说明 / 默认值 等，逐行翻
                var cfgInfoType = FindType("LethalConfig.MonoBehaviours.ConfigInfoBox");
                if (cfgInfoType != null)
                {
                    var setCfgInfo = cfgInfoType.GetMethod("SetConfigInfo", flags, null, new[] { typeof(string) }, null);
                    if (setCfgInfo != null)
                        harmony.Patch(setCfgInfo, postfix: new HarmonyMethod(Get("ConfigInfoPostfix")));
                }

                // 左侧模组列表项：set_Mod 里把 ModInfo.Name 写进 textMesh
                var listItemType = FindType("LethalConfig.MonoBehaviours.ModListItem");
                if (listItemType != null)
                {
                    var setMod = listItemType.GetMethod("set_Mod", flags);
                    if (setMod != null)
                        harmony.Patch(setMod, postfix: new HarmonyMethod(Get("ModListPostfix")));
                }

                _patched = true;
                // 行文本（条目名）与说明框都挂在子类重写的 GetDescription / UpdateAppearance 上：
                // 基类这两处被 BoolCheckBox / EnumDropDown 等重写，只挂基类对下拉、输入框不生效。
                PatchControllerOverrides(harmony);
                _log?.LogInfo("[配置页标题] 已接管 LethalConfig 的分区标题、条目名、说明与模组信息框（取消对应勾选即恢复英文）。");
                return true;
            }
            catch (Exception e)
            {
                _log?.LogWarning("[配置页标题] 挂接 LethalConfig 失败：" + e.Message);
                return false;
            }
        }

        static MethodInfo Get(string name)
        {
            return typeof(SectionTitles).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic);
        }

        static readonly System.Collections.Generic.HashSet<string> _patchedMembers = new System.Collections.Generic.HashSet<string>();

        /// <summary>
        /// 遍历所有已加载程序集里继承自 ModConfigController 的具体类型，把它们各自解析到的
        /// GetDescription / UpdateAppearance（通常是泛型基类上的重写）逐个挂上补丁。
        /// 只挂基类的话，下拉框、输入框这些重写了方法的子类完全走不到补丁。
        /// </summary>
        static void PatchControllerOverrides(Harmony harmony)
        {
            try
            {
                var baseType = FindType("LethalConfig.MonoBehaviours.Components.ModConfigController");
                if (baseType == null) return;
                var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                int n = 0;
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    Type[] types;
                    try { types = asm.GetTypes(); }
                    catch { continue; }
                    foreach (var t in types)
                    {
                        if (t == null || t.ContainsGenericParameters) continue;
                        if (!baseType.IsAssignableFrom(t)) continue;

                        foreach (var name in new[] { "GetDescription", "UpdateAppearance" })
                        {
                            MethodInfo mi;
                            try { mi = t.GetMethod(name, flags, null, Type.EmptyTypes, null); }
                            catch { continue; }
                            if (mi == null || mi.DeclaringType == null || mi.DeclaringType.ContainsGenericParameters) continue;

                            var key = mi.DeclaringType.FullName + "::" + name;
                            if (!_patchedMembers.Add(key)) continue;

                            var fix = name == "GetDescription" ? "DescriptionPostfix" : "AppearancePostfix";
                            harmony.Patch(mi, postfix: new HarmonyMethod(Get(fix)));
                            n++;
                        }
                    }
                }
                if (n > 0) _log?.LogInfo("[配置页标题] 已接管配置项行文本与说明框 " + n + " 处（含下拉框、输入框等子类）。");
            }
            catch (Exception e) { Warn(e); }
        }

        /// <summary>沿继承链找字段：LethalConfig 把 BaseConfigItem / nameTextComponent 放在基类的私有字段里。</summary>
        static FieldInfo FindField(Type t, string name)
        {
            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            while (t != null)
            {
                var f = t.GetField(name, flags);
                if (f != null) return f;
                t = t.BaseType;
            }
            return null;
        }

        static object GetItemName(object item)
        {
            if (item == null) return null;
            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var p = item.GetType().GetProperty("Name", flags) ?? item.GetType().GetProperty("UnderlyingName", flags);
            return p?.GetValue(item, null);
        }

        static bool Active(string category)
        {
            try { return _allowed(category); }
            catch { return true; }
        }

        static void SectionPostfix(object __instance, string __0)
        {
            if (!_patched || __instance == null || string.IsNullOrEmpty(__0) || !Active("sections")) return;
            string zh = Translate(SectionMap, "[" + __0 + "]") ?? Translate(SectionMap, __0);
            if (zh == null) return;
            try
            {
                SetFieldText(__instance, "textMesh", zh);
                _hits++;
            }
            catch (Exception e) { Warn(e); }
        }

        static void ItemPostfix(object __instance)
        {
            if (!_patched || __instance == null || !Active("entries")) return;
            try
            {
                var item = FindField(__instance.GetType(), "BaseConfigItem")?.GetValue(__instance);
                var raw = GetItemName(item) as string;
                if (string.IsNullOrEmpty(raw)) return;
                var zh = Translate(NameMap, raw);
                if (zh == null) return;
                SetFieldText(__instance, "nameTextComponent", zh);
                _hits++;
            }
            catch (Exception e) { Warn(e); }
        }

        /// <summary>
        /// 行文本最终由 UpdateAppearance 写成「[* ]名称」，条目名在这里再翻一遍，
        /// 否则 SetConfigItem 之后一刷新就被覆盖回英文。
        /// </summary>
        static void AppearancePostfix(object __instance)
        {
            if (!_patched || __instance == null || !Active("entries")) return;
            try
            {
                var item = FindField(__instance.GetType(), "BaseConfigItem")?.GetValue(__instance);
                if (item == null) return;
                var raw = GetItemName(item) as string;
                if (string.IsNullOrEmpty(raw)) return;
                var zh = Translate(NameMap, raw);
                if (zh == null) return;

                bool starred = false;
                try
                {
                    var p = item.GetType().GetProperty("HasValueChanged", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (p != null) starred = (bool)p.GetValue(item, null);
                }
                catch { }

                SetFieldText(__instance, "nameTextComponent", (starred ? "* " : "") + zh);
                _hits++;
            }
            catch (Exception e) { Warn(e); }
        }

        /// <summary>
        /// 说明框是「&lt;b&gt;条目名&lt;/b&gt;\n\n说明\n\nDefault: 值」这样拼好的多行富文本，
        /// 整串查表永远不命中，所以按行翻；行内带 TMP 标签时拆掉标签再翻、再按原标签拼回。
        /// </summary>
        static void DescriptionPostfix(object __instance, ref string __result)
        {
            if (!_patched || __instance == null || !Active("descriptions") || string.IsNullOrEmpty(__result)) return;
            try
            {
                var lines = __result.Replace("\r\n", "\n").Split('\n');
                bool changed = false;
                for (int i = 0; i < lines.Length; i++)
                {
                    var zh = TranslateLine(lines[i]);
                    if (zh != null && zh != lines[i])
                    {
                        lines[i] = zh;
                        changed = true;
                    }
                }
                if (changed) __result = string.Join("\n", lines);
            }
            catch (Exception e) { Warn(e); }
        }

        /// <summary>单行翻译：整行 → 去掉 TMP 标签后 → 「标签: 值」的右半段。</summary>
        static string TranslateLine(string line)
        {
            if (string.IsNullOrEmpty(line)) return null;
            var s = line;
            var zh = Translate(NameMap, s);
            if (zh != null) return zh;

            // <b>xxx</b>、<color=#fff>xxx</color> 这类
            if (s.Length > 2 && s[0] == '<')
            {
                int open = s.IndexOf('>');
                int close = s.LastIndexOf('<');
                if (open > 0 && close > open)
                {
                    var prefix = s.Substring(0, open + 1);
                    var inner = s.Substring(open + 1, close - open - 1);
                    var suffix = s.Substring(close);
                    zh = Translate(NameMap, inner.Trim());
                    if (zh != null) return prefix + zh + suffix;
                }
            }

            // 「默认值:Default」「Default: Vanilla」这类行，只翻冒号右边的值
            int colon = s.IndexOf(':');
            if (colon <= 0 && s.IndexOf('：') > 0) colon = s.IndexOf('：');
            if (colon > 0 && colon < s.Length - 1)
            {
                var head = s.Substring(0, colon + 1);
                var tail = s.Substring(colon + 1).Trim();
                zh = Translate(NameMap, tail);
                if (zh != null) return head + " " + zh;
            }
            return null;
        }

        /// <summary>
        /// 右侧「模组信息」是一整段多行文本（名称 / 作者 / 版本 / 说明）。
        /// 逐行按译名表翻译，命中哪行换哪行。
        /// </summary>
        static void ModInfoPostfix(object __instance)
        {
            if (!_patched || __instance == null || !Active("mod-names")) return;
            try
            {
                var tmp = FindField(__instance.GetType(), "modInfoText")?.GetValue(__instance);
                if (tmp == null) return;
                var p = tmp.GetType().GetProperty("text", BindingFlags.Instance | BindingFlags.Public);
                if (p == null) return;
                var cur = p.GetValue(tmp, null) as string;
                if (string.IsNullOrEmpty(cur)) return;

                var parts = cur.Replace("\r\n", "\n").Split('\n');
                bool changed = false;
                for (int i = 0; i < parts.Length; i++)
                {
                    var line = parts[i].Trim();
                    if (line.Length == 0) continue;
                    var zh = Translate(NameMap, line);
                    if (zh != null && zh != parts[i])
                    {
                        parts[i] = zh;
                        changed = true;
                    }
                }
                if (changed) p.SetValue(tmp, string.Join("\n", parts), null);
            }
            catch (Exception e) { Warn(e); }
        }

        /// <summary>
        /// 左侧模组列表：set_Mod 会把 ModInfo.Name 写进 textMesh，这里按译名表改成中文。
        /// 未命中就保留原名（后续可在日志里看到原始名）。
        /// </summary>
        static void ModListPostfix(object __instance)
        {
            if (!_patched || __instance == null || !Active("mod-names")) return;
            try
            {
                var t = __instance.GetType();
                var modField = t.GetField("_mod", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                var mod = modField?.GetValue(__instance);
                if (mod == null) return;
                var info = mod.GetType().GetProperty("ModInfo", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(mod, null)
                           ?? mod.GetType().GetField("ModInfo", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(mod);
                if (info == null) return;
                var raw = info.GetType().GetProperty("Name", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(info, null) as string;
                if (string.IsNullOrEmpty(raw)) return;

                var zh = Translate(NameMap, raw);
                if (zh == null)
                {
                    if (_verbose) _log?.LogInfo("[配置页标题] 模组名未命中译名：" + raw);
                    return;
                }
                SetFieldText(__instance, "textMesh", zh);
                _hits++;
            }
            catch (Exception e) { Warn(e); }
        }

        /// <summary>
        /// 右侧「配置项说明」框是一整段多行文本：第一行是条目名，下面是说明与默认值。
        /// 逐行按译名表翻译，命中哪行换哪行；未命中的行原样保留。
        /// </summary>
        static void ConfigInfoPostfix(object __instance)
        {
            if (!_patched || __instance == null) return;
            if (!Active("entries") && !Active("descriptions")) return;
            try
            {
                var tmp = FindField(__instance.GetType(), "configInfoText")?.GetValue(__instance);
                if (tmp == null) return;
                var p = tmp.GetType().GetProperty("text", BindingFlags.Instance | BindingFlags.Public);
                if (p == null || !p.CanWrite) return;
                var cur = p.GetValue(tmp, null) as string;
                if (string.IsNullOrEmpty(cur)) return;

                var parts = cur.Replace("\r\n", "\n").Split('\n');
                bool changed = false;
                for (int i = 0; i < parts.Length; i++)
                {
                    var line = parts[i].Trim();
                    if (line.Length == 0) continue;
                    // 第一行是条目名，走条目名开关；其余是说明，走说明开关
                    bool gate = i == 0 ? Active("entries") : Active("descriptions");
                    if (!gate) continue;
                    var zh = TranslateLine(line);
                    if (zh != null && zh != parts[i])
                    {
                        parts[i] = zh;
                        changed = true;
                    }
                }
                if (changed) p.SetValue(tmp, string.Join("\n", parts), null);
            }
            catch (Exception e) { Warn(e); }
        }

        static void SetFieldText(object instance, string fieldName, string text)
        {
            var tmp = FindField(instance.GetType(), fieldName)?.GetValue(instance);
            if (tmp == null) return;
            var p = tmp.GetType().GetProperty("text", BindingFlags.Instance | BindingFlags.Public);
            if (p == null || !p.CanWrite) return;
            p.SetValue(tmp, text, null);
        }

        static void Warn(Exception e)
        {
            if (_warns++ < 3) _log?.LogWarning("[配置页标题] 写入文本失败：" + e.Message);
        }

        /// <summary>
        /// 开关变化后，把已经渲染在面板上的分区标题与条目名按当前状态重写一遍。
        /// LethalConfig 只在构建面板时调一次 SetSectionName / SetConfigItem，关掉本包之后
        /// 已经写进 TMP 的中文没人改回去，看起来像"开关没生效"，所以这里主动刷。
        /// 分组标题的原始名保存在 SectionHeader.sectionName，条目原始名取自 BaseConfigItem.UnderlyingName，
        /// 因此关掉时能准确回退成英文原文（不会残留半截中文）。
        /// </summary>
        public static void RefreshRendered()
        {
            if (!_patched) return;
            int sec = 0, ent = 0;
            try
            {
                var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

                var sectionType = FindType("LethalConfig.MonoBehaviours.SectionHeader");
                if (sectionType != null)
                {
                    var nameProp = sectionType.GetProperty("sectionName", flags);
                    bool on = Active("sections");
                    foreach (var inst in Resources.FindObjectsOfTypeAll(sectionType))
                    {
                        if (inst == null) continue;
                        var raw = nameProp?.GetValue(inst, null) as string;
                        if (string.IsNullOrEmpty(raw)) continue;
                        var zh = on ? (Translate(SectionMap, "[" + raw + "]") ?? Translate(SectionMap, raw)) : null;
                        SetFieldText(inst, "textMesh", "[" + (zh ?? raw) + "]");
                        sec++;
                    }
                }

                var ctrlType = FindType("LethalConfig.MonoBehaviours.Components.ModConfigController");
                if (ctrlType != null)
                {
                    var itemField = ctrlType.GetField("BaseConfigItem", flags);
                    var textField = ctrlType.GetField("nameTextComponent", flags);
                    bool on = Active("entries");
                    foreach (var inst in Resources.FindObjectsOfTypeAll(ctrlType))
                    {
                        if (inst == null) continue;
                        var item = itemField?.GetValue(inst);
                        if (item == null) continue;
                        var nameProp = item.GetType().GetProperty("UnderlyingName", flags);
                        var raw = nameProp?.GetValue(item, null) as string;
                        if (string.IsNullOrEmpty(raw)) continue;

                        var tmp = textField?.GetValue(inst);
                        if (tmp == null) continue;
                        var p = tmp.GetType().GetProperty("text", BindingFlags.Instance | BindingFlags.Public);
                        if (p == null || !p.CanWrite) continue;

                        // LethalConfig 会给"改过值"的条目名加 "* " 前缀，刷新时保留
                        var cur = p.GetValue(tmp, null) as string ?? string.Empty;
                        bool starred = cur.StartsWith("* ", StringComparison.Ordinal);
                        var zh = on ? Translate(NameMap, raw) : null;
                        p.SetValue(tmp, starred ? "* " + (zh ?? raw) : (zh ?? raw), null);
                        ent++;
                    }
                }
            }
            catch (Exception e) { Warn(e); }

            if (sec > 0 || ent > 0)
                _log?.LogInfo("[配置页标题] 已按当前开关刷新已显示的分区标题 " + sec + " 个、条目名 " + ent + " 条。");
        }

        public static int HitCount { get { return _hits; } }
    }
}
