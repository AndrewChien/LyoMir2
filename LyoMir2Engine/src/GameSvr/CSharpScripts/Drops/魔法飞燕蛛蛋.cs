using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/魔法飞燕蛛蛋.txt
    /// Key：Drops/魔法飞燕蛛蛋
    /// </summary>
    public sealed class Drops_魔法飞燕蛛蛋_3c381a38 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/魔法飞燕蛛蛋");


            registry.Drops.Register(table);
        }
    }
}
