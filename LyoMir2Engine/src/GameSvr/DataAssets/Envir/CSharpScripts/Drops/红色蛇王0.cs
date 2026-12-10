using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/红色蛇王0.txt
    /// Key：Drops/红色蛇王0
    /// </summary>
    public sealed class Drops_红色蛇王0_5eb63963 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/红色蛇王0");


            registry.Drops.Register(table);
        }
    }
}
