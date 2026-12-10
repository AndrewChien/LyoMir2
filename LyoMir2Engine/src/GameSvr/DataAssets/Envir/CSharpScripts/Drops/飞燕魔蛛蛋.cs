using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/飞燕魔蛛蛋.txt
    /// Key：Drops/飞燕魔蛛蛋
    /// </summary>
    public sealed class Drops_飞燕魔蛛蛋_8bc37a95 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/飞燕魔蛛蛋");


            registry.Drops.Register(table);
        }
    }
}
