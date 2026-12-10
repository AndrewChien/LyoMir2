using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/飞燕魔蛛蛋0.txt
    /// Key：Drops/飞燕魔蛛蛋0
    /// </summary>
    public sealed class Drops_飞燕魔蛛蛋0_a4d74caa : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/飞燕魔蛛蛋0");


            registry.Drops.Register(table);
        }
    }
}
