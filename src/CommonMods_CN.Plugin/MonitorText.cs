using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using BepInEx.Logging;
using HarmonyLib;
using TMPro;

namespace CommonMods_CN
{
    /// <summary>
    /// 飞船监视器墙补译。
    ///
    /// 为什么需要它：LC 汉化的全局 TMP 钩子会把「指标状态文本」整类跳过
    /// （DAY 104 / QUOTA 26 / PLAYERS ALIVE: 1/1 / SHIP SCRAP: $19064 都属于这一类），
    /// 所以写多少条文本规则都不会被应用到这些屏幕。这里在 TMP 文本赋值之后自己补一次。
    ///
    /// 规则来自 rules/monitor.cfg：
    ///   monitor:<原文前缀>=<译文>     前缀替换，译文里的 {0} 代表前缀之后的剩余内容
    ///   value:<正则>=<替换>           对整串做片段替换，处理“3 DAYS”“5:02 PM”这类值
    /// 只处理长度不超过 96、首字符是大写字母的文本，只做前缀比较与短正则，无逐帧扫描。
    /// </summary>
    internal static class MonitorText
    {
        struct Rule
        {
            public string Prefix;
            public string Target;
            public bool HasSlot;
        }

        struct ValueRule
        {
            public Regex Pattern;
            public string Replacement;
        }

        static Rule[] _rules = new Rule[0];
        static ValueRule[] _valueRules = new ValueRule[0];
        static ManualLogSource _log;

        /// <summary>跟随“游戏界面”开关；关闭时规则表清空，钩子直接原样返回。</summary>
        internal static bool Enabled = true;

        internal static void Initialize(ManualLogSource log)
        {
            _log = log;
            Reload();
        }

        internal static void Reload()
        {
            if (!Enabled)
            {
                _rules = new Rule[0];
                _valueRules = new ValueRule[0];
                if (_log != null) _log.LogInfo("[监视器墙] 已关闭，屏幕文本不补译");
                return;
            }

            var list = new List<Rule>();
            var values = new List<ValueRule>();
            try
            {
                string file = Path.Combine(LiveApply.FindRulesDir(), Core.MonitorFile);
                if (File.Exists(file))
                {
                    foreach (var raw in File.ReadAllLines(file))
                    {
                        var line = raw.Trim();
                        if (line.Length == 0 || line[0] == '#') continue;

                        if (line.StartsWith("monitor:", StringComparison.Ordinal))
                        {
                            var body = line.Substring(8);
                            int sep = body.IndexOf('=');
                            if (sep <= 0) continue;

                            var prefix = body.Substring(0, sep);
                            var target = body.Substring(sep + 1);
                            if (prefix.Length == 0 || target.Length == 0) continue;

                            list.Add(new Rule
                            {
                                Prefix = prefix,
                                Target = target,
                                HasSlot = target.Contains("{0}")
                            });
                        }
                        else if (line.StartsWith("value:", StringComparison.Ordinal))
                        {
                            var body = line.Substring(6);
                            int sep = FindSeparator(body);
                            if (sep <= 0) continue;

                            var pattern = body.Substring(0, sep);
                            var replacement = body.Substring(sep + 1);
                            if (pattern.Length == 0) continue;

                            try
                            {
                                values.Add(new ValueRule
                                {
                                    Pattern = new Regex(pattern),
                                    Replacement = replacement
                                });
                            }
                            catch (Exception e)
                            {
                                if (_log != null) _log.LogWarning("[监视器墙] 正则无效，已跳过：" + pattern + "｜" + e.Message);
                            }
                        }
                    }
                }
            }
            catch (Exception e)
            {
                if (_log != null) _log.LogWarning("[监视器墙] 读取规则失败：" + e.Message);
            }

            _rules = list.ToArray();
            _valueRules = values.ToArray();
            if (_log != null)
                _log.LogInfo("[监视器墙] 已加载屏幕文本规则 " + _rules.Length + " 条、值规则 " + _valueRules.Length + " 条");
        }

        // 模式里允许用 \= 表示字面等号
        static int FindSeparator(string body)
        {
            for (int i = 0; i < body.Length; i++)
            {
                if (body[i] == '\\') { i++; continue; }
                if (body[i] == '=') return i;
            }
            return -1;
        }

        // 中文文本里是否还残留 ASCII 大写字母；没有就不可能命中前缀或值规则，直接跳过
        static bool HasUpperAscii(string s)
        {
            for (int i = 0; i < s.Length; i++)
            {
                char x = s[i];
                if (x >= 'A' && x <= 'Z') return true;
            }
            return false;
        }

        internal static string Translate(string value)
        {
            if (string.IsNullOrEmpty(value)) return value;
            if (value.Length > 96) return value;

            // 彩色屏幕的文本常以 <color=#xxxxxx> 开头，先跳过标签再判定首字符，
            // 但保留标签本身，避免把颜色弄丢
            int start = 0;
            if (value[0] == '<')
            {
                int gt = value.IndexOf('>');
                if (gt > 0 && gt + 1 < value.Length) start = gt + 1;
            }

            var head = start > 0 ? value.Substring(0, start) : string.Empty;
            var body = start > 0 ? value.Substring(start) : value;
            if (body.Length == 0) return value;

            char c = body[0];
            bool letter = c >= 'A' && c <= 'Z';
            // 促销屏形如“1 SALE\n85% OFF”，首字符是数字，只放行很短的数字开头文本
            bool digit = c >= '0' && c <= '9';
            // 中文开头的文本也要过一遍：LC 汉化或其它包可能已把标题画成中文，
            // 但标题后面跟着的“3 DAYS”“5:02 PM”仍是英文，需要值规则处理
            bool cjk = (c >= '\u4E00' && c <= '\u9FFF') || (c >= '\u3000' && c <= '\u303F') || (c >= '\uFF00' && c <= '\uFFEF');

            if (!letter && !digit && !cjk) return value;
            if (digit && body.Length > 24) return value;
            if (cjk && !HasUpperAscii(body)) return value;

            var result = body;

            for (int i = 0; i < _rules.Length; i++)
            {
                var r = _rules[i];
                if (!result.StartsWith(r.Prefix, StringComparison.Ordinal)) continue;

                if (!r.HasSlot) { result = r.Target; break; }
                var rest = result.Substring(r.Prefix.Length);
                result = r.Target.Replace("{0}", rest);
                break;
            }

            for (int i = 0; i < _valueRules.Length; i++)
            {
                var v = _valueRules[i];
                if (!v.Pattern.IsMatch(result)) continue;
                result = v.Pattern.Replace(result, v.Replacement);
            }

            return head.Length > 0 ? head + result : result;
        }
    }

    [HarmonyPatch(typeof(TMP_Text), "set_text")]
    internal static class MonitorTextPatch
    {
        internal static bool Disabled;
        [ThreadStatic] internal static bool Applying;

        [HarmonyPostfix]
        static void Postfix(TMP_Text __instance, string value)
        {
            if (Disabled || __instance == null || string.IsNullOrEmpty(value)) return;
            if (Applying) return;

            var translated = MonitorText.Translate(value);
            if (string.Equals(translated, value, StringComparison.Ordinal)) return;

            Applying = true;
            try { __instance.text = translated; }
            catch { }
            finally { Applying = false; }
        }
    }
}
