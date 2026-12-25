using System;
using System.IO;
using CommonMods_CN;

// 离线自检：在真实整合包目录上直接跑一遍部署逻辑，验证分类、条数、上限改写是否符合预期。
class Program
{
    static int Main(string[] args)
    {
        string root = args.Length > 0 ? args[0] : @"D:\Mods\R2\LethalCompany\profiles\V81_Yz_Wesleys_Moons\BepInEx";
        string rules = args.Length > 1 ? args[1] : Path.Combine(AppContext.BaseDirectory, "rules");
        Console.WriteLine("BepInEx 根目录：" + root);
        Console.WriteLine("规则目录：" + rules);
        Console.WriteLine("--------------------------------------------");
        try
        {
            Core.Run(root, rules, s => Console.WriteLine("[日志] " + s));
            return 0;
        }
        catch (Exception e)
        {
            Console.WriteLine("[异常] " + e);
            return 1;
        }
    }
}
