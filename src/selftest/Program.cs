using System;
using System.IO;
using CommonMods_CN;

// 离线自检：在真实整合包目录上跑一遍部署逻辑，验证规则定位、分类、条数与上限改写。
// 用法：selftest <BepInEx 根目录> [rules 提示目录] [off=config,game]
//   off= 列出要模拟“取消勾选”的范围：config（模组配置页）/ game（游戏界面）
class Program
{
    static int Main(string[] args)
    {
        string root = args.Length > 0 ? args[0] : @"D:\Mods\R2\LethalCompany\profiles\V81_Yz_Wesleys_Moons\BepInEx";
        string hint = args.Length > 1 ? args[1] : Path.Combine(AppContext.BaseDirectory, "rules");

        var sel = new Core.Selection();
        for (int i = 2; i < args.Length; i++)
        {
            if (!args[i].StartsWith("off=", StringComparison.OrdinalIgnoreCase)) continue;
            foreach (var raw in args[i].Substring(4).Split(','))
            {
                switch (raw.Trim().ToLowerInvariant())
                {
                    case "config": sel.ConfigPage = false; break;
                    case "game": sel.GameInterface = false; break;
                }
            }
        }

        Console.WriteLine("BepInEx 根目录：" + root);
        Console.WriteLine("规则提示目录：" + hint);

        string rules = Core.FindRulesDir(hint);
        Console.WriteLine("解析出的规则目录：" + (rules ?? "(未找到)"));
        Console.WriteLine("--------------------------------------------");
        if (rules == null) return 2;

        try
        {
            Core.Run(root, rules, true, sel, true, true, s => Console.WriteLine("[日志] " + s));
            return 0;
        }
        catch (Exception e)
        {
            Console.WriteLine("[异常] " + e);
            return 1;
        }
    }
}
