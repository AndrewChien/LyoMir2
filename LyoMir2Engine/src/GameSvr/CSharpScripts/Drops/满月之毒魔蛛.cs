using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/满月之毒魔蛛.txt
    /// Key：Drops/满月之毒魔蛛
    /// </summary>
    public sealed class Drops_满月之毒魔蛛_9d70d224 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/满月之毒魔蛛");


            registry.Drops.Register(table);
        }
    }
}
