using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/神石毒魔蛛.txt
    /// Key：Drops/神石毒魔蛛
    /// </summary>
    public sealed class Drops_神石毒魔蛛_5fe6cbbf : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/神石毒魔蛛");


            registry.Drops.Register(table);
        }
    }
}
