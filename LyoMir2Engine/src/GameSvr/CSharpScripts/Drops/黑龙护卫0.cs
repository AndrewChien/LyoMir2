using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑龙护卫0.txt
    /// Key：Drops/黑龙护卫0
    /// </summary>
    public sealed class Drops_黑龙护卫0_c7b2bd16 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑龙护卫0");


            registry.Drops.Register(table);
        }
    }
}
