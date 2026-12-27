using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Logging;
using HarmonyLib;
using TMPro;

namespace CommonMods_CN
{
    /// <summary>
    /// 自定义服装名汉化。
    /// MoreSuits / TooManySuits 这类模组直接把 moresuits 目录里的贴图文件名当成服装名，
    /// 这个名字既不进翻译表也不经过规则文件，所以只能在显示层替换：
    ///   衣柜提示「更换服装:GlowStick03Lime」
    ///   终端 Suits 商店列表行「GlowStick03Lime   $60」
    /// 只覆盖这三种固定形态（整串、冒号后、行首+空白），不做自由文本替换，避免误伤其它英文句子。
    /// 规则：rules/suits.cfg，每行 suit:英文=中文。
    /// </summary>
    internal static class SuitNames
    {
        struct Entry
        {
            public string En;
            public string Cn;
        }

        static Entry[] _entries = new Entry[0];
        static ManualLogSource _log;

        /// <summary>跟随“游戏界面”开关。</summary>
        internal static bool Enabled = true;

        internal static void Initialize(ManualLogSource log)
        {
            _log = log;
            Reload();
        }

        internal static void Reload()
        {
            var list = new List<Entry>();
            if (Enabled)
            {
                try
                {
                    string file = Path.Combine(LiveApply.FindRulesDir(), Core.SuitFile);
                    if (File.Exists(file))
                    {
                        foreach (var raw in File.ReadAllLines(file))
                        {
                            var line = raw.Trim();
                            if (line.Length == 0 || line[0] == '#') continue;
                            if (!line.StartsWith("suit:", StringComparison.OrdinalIgnoreCase)) continue;

                            var body = line.Substring(5);
                            int sep = body.IndexOf('=');
                            if (sep <= 0) continue;

                            string en = body.Substring(0, sep).Trim();
                            string cn = body.Substring(sep + 1).Trim();
                            if (en.Length == 0 || cn.Length == 0) continue;
                            list.Add(new Entry { En = en, Cn = cn });
                        }
                    }
                }
                catch (Exception e)
                {
                    if (_log != null) _log.LogWarning("[服装名] 读取规则失败：" + e.Message);
                }
            }

            // 长名优先，避免 Glow 先吃掉 GlowStick03Lime
            list.Sort((a, b) => b.En.Length.CompareTo(a.En.Length));
            _entries = list.ToArray();

            if (_log != null)
                _log.LogInfo("[服装名] 已加载 " + _entries.Length + " 条");
        }

        static bool HasAsciiLetter(string s)
        {
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z')) return true;
            }
            return false;
        }

        internal static string Translate(string value)
        {
            var es = _entries;
            if (es.Length == 0 || string.IsNullOrEmpty(value)) return value;
            if (value.Length > 400 || !HasAsciiLetter(value)) return value;

            string s = value;
            for (int i = 0; i < es.Length; i++)
            {
                var e = es[i];
                if (s.IndexOf(e.En, StringComparison.Ordinal) < 0) continue;
                s = ReplaceOne(s, e.En, e.Cn);
            }
            return s;
        }

        /// <summary>只在三种固定形态上替换：整串 / 冒号后到串尾 / 行首后接空白。</summary>
        static string ReplaceOne(string s, string en, string cn)
        {
            // 1) 整串就是名字
            if (string.Equals(s, en, StringComparison.Ordinal)) return cn;

            // 2) 提示语「xxx:名字」「xxx：名字」
            if (s.EndsWith(":" + en, StringComparison.Ordinal) ||
                s.EndsWith("：" + en, StringComparison.Ordinal))
                return s.Substring(0, s.Length - en.Length) + cn;

            // 3) 列表行「名字 + 空格/制表符 + …」（终端 Suits 商店）
            if (s.StartsWith(en + " ", StringComparison.Ordinal) || s.StartsWith(en + "\t", StringComparison.Ordinal))
                return cn + s.Substring(en.Length);

            int at = s.IndexOf("\n" + en + " ", StringComparison.Ordinal);
            if (at < 0) at = s.IndexOf("\n" + en + "\t", StringComparison.Ordinal);
            if (at >= 0)
                return s.Substring(0, at + 1) + cn + s.Substring(at + 1 + en.Length);

            return s;
        }
    }

    /// <summary>
    /// 在 TMP 文本赋值之后替换服装名。MonitorText 的补丁只管监视器墙的指标文本，两者互不干扰。
    /// </summary>
    [HarmonyPatch(typeof(TMP_Text), "set_text")]
    internal static class SuitNamePatch
    {
        static bool _busy;

        static void Postfix(TMP_Text __instance, string value)
        {
            if (_busy) return;
            if (!SuitNames.Enabled) return;

            string replaced;
            try { replaced = SuitNames.Translate(value); }
            catch { return; }

            if (string.Equals(replaced, value, StringComparison.Ordinal)) return;

            _busy = true;
            try { __instance.text = replaced; }
            catch { }
            finally { _busy = false; }
        }
    }
}
