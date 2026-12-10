using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/金胜战士.txt
    /// Key：Drops/金胜战士
    /// </summary>
    public sealed class Drops_金胜战士_8b6a10e3 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/金胜战士");


            registry.Drops.Register(table);
        }
    }
}
