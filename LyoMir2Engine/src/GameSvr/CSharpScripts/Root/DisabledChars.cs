using System;
using GameSvr.Scripting;

namespace LomScripts.Root.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/DisabledChars.txt
    /// Key：DisabledChars
    /// </summary>
    public sealed class Root_DisabledChars_4639a2dc : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            registry.RootConfigs.RegisterDisabledChars(new DisabledCharsDefinition(Array.Empty<string>()));
        }
    }
}
