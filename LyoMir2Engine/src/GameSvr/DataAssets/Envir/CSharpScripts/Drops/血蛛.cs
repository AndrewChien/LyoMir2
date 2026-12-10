using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/血蛛.txt
    /// Key：Drops/血蛛
    /// </summary>
    public sealed class Drops_血蛛_2dcb71ce : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/血蛛");


            registry.Drops.Register(table);
        }
    }
}
