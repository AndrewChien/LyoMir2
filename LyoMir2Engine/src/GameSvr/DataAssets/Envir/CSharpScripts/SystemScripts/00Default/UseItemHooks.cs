using System;
using GameSvr.Scripting;

namespace LomScripts.SystemScripts._00Default
{
    /// <summary>
    /// 对齐：Envir/SystemScripts/00Default/UseItems.txt（已迁移：1~6、7~32、50~76、99、299~305、500~542）。
    /// 说明：UseItems.txt 大量使用 #INSERT 引入子脚本；C# 侧改为通过 registry.Import(...) 组合导入子模块。
    /// </summary>
    [ScriptModule("SystemScripts/00Default/UseItemHooks")]
    public sealed class UseItemHooks : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            if (registry == null)
            {
                throw new ArgumentNullException(nameof(registry));
            }

            registry.Import("SystemScripts/00Default/UseItems/Part01_12_99");
            registry.Import("SystemScripts/00Default/UseItems/Part13_32");
            registry.Import("SystemScripts/00Default/UseItems/Part50_76");
            registry.Import("SystemScripts/00Default/UseItems/Part299_305");
            registry.Import("SystemScripts/00Default/UseItems/Part500_542");
            registry.Import("SystemScripts/00Default/UseItems/StdModeFuncItems");
        }
    }
}
