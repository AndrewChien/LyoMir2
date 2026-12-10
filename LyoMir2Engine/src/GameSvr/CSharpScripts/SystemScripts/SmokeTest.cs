using System;
using GameSvr.Scripting;

namespace LyoMir2.CSharpScripts.SystemScripts
{
    [ScriptModule("system/smoke-test")]
    public sealed class SmokeTest : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            registry.Register("system/smoke-test", new Action(() => { }));
        }
    }
}
