using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Logging;
using Mono.Cecil;

namespace CommonMods_CN
{
    /// <summary>
    /// BepInEx 预加载器补丁入口。加载时机早于所有插件，确保 LC_Chinese_Project 读目录前规则已就位。
    /// </summary>
    public static class Patcher
    {
        static ManualLogSource _log;

        public static IEnumerable<string> TargetDLLs
        {
            get { return Enumerable.Empty<string>(); }
        }

        public static void Patch(AssemblyDefinition assembly)
        {
            // 不改任何程序集，仅借预加载钩子执行部署。
        }

        public static void Initialize()
        {
            try
            {
                _log = Logger.CreateLogSource("CommonMods_CN");
                string dllDir = ResolvePatcherDir();
                string bepRoot = FindBepInExRoot(dllDir);
                Core.Run(bepRoot, Path.Combine(dllDir, "rules"), s => _log.LogInfo(s));
            }
            catch (Exception e)
            {
                if (_log != null) _log.LogError("部署失败：" + e);
                else Console.WriteLine("[CommonMods_CN] 部署失败：" + e);
            }
        }

        static string FindBepInExRoot(string startDir)
        {
            // 不同安装器会把同一个包放到不同深度：
            //   手动解压： BepInEx\patchers\CommonMods_CN\
            //   r2modman： BepInEx\patchers\<作者-包名>\CommonMods_CN\
            // 因此不能按固定层数向上推算，改为向上找名为 BepInEx 的目录。
            try
            {
                var dir = new DirectoryInfo(startDir);
                while (dir != null)
                {
                    if (string.Equals(dir.Name, "BepInEx", StringComparison.OrdinalIgnoreCase))
                        return dir.FullName;
                    dir = dir.Parent;
                }
            }
            catch { }
            return Path.GetDirectoryName(Path.GetDirectoryName(startDir));
        }

        static string ResolvePatcherDir()
        {
            try
            {
                string loc = typeof(Patcher).Assembly.Location;
                if (!string.IsNullOrEmpty(loc) && File.Exists(loc))
                    return Path.GetDirectoryName(loc);
            }
            catch { }
            return Path.Combine(Directory.GetCurrentDirectory(), "BepInEx", "patchers", "CommonMods_CN");
        }
    }
}
