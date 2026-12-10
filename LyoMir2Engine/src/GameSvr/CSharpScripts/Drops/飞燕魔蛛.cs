using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/飞燕魔蛛.txt
    /// Key：Drops/飞燕魔蛛
    /// </summary>
    public sealed class Drops_飞燕魔蛛_d54c5ff7 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/飞燕魔蛛");


            registry.Drops.Register(table);
        }
    }
}
