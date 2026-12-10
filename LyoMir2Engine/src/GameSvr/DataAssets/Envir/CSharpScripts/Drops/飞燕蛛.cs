using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/飞燕蛛.txt
    /// Key：Drops/飞燕蛛
    /// </summary>
    public sealed class Drops_飞燕蛛_5951abe1 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/飞燕蛛");


            registry.Drops.Register(table);
        }
    }
}
