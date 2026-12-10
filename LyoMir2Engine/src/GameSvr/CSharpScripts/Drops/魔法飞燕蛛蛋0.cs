using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/魔法飞燕蛛蛋0.txt
    /// Key：Drops/魔法飞燕蛛蛋0
    /// </summary>
    public sealed class Drops_魔法飞燕蛛蛋0_1d12b2a0 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/魔法飞燕蛛蛋0");


            registry.Drops.Register(table);
        }
    }
}
