using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/魔法飞燕蛛.txt
    /// Key：Drops/魔法飞燕蛛
    /// </summary>
    public sealed class Drops_魔法飞燕蛛_9f29f9e5 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/魔法飞燕蛛");


            registry.Drops.Register(table);
        }
    }
}
