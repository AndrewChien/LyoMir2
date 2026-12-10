using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑蛇王0.txt
    /// Key：Drops/黑蛇王0
    /// </summary>
    public sealed class Drops_黑蛇王0_defd3a14 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑蛇王0");


            registry.Drops.Register(table);
        }
    }
}
