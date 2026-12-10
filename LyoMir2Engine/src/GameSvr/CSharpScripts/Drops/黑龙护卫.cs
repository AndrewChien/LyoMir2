using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑龙护卫.txt
    /// Key：Drops/黑龙护卫
    /// </summary>
    public sealed class Drops_黑龙护卫_9b6522dc : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑龙护卫");


            registry.Drops.Register(table);
        }
    }
}
