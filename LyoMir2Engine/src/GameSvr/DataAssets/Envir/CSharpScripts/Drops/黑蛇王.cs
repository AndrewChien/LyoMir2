using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑蛇王.txt
    /// Key：Drops/黑蛇王
    /// </summary>
    public sealed class Drops_黑蛇王_508eef9d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑蛇王");


            registry.Drops.Register(table);
        }
    }
}
