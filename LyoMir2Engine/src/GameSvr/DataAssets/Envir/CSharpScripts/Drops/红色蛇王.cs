using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/红色蛇王.txt
    /// Key：Drops/红色蛇王
    /// </summary>
    public sealed class Drops_红色蛇王_c2743ced : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/红色蛇王");


            registry.Drops.Register(table);
        }
    }
}
