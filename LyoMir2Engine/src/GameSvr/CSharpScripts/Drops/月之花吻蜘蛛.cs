using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/月之花吻蜘蛛.txt
    /// Key：Drops/月之花吻蜘蛛
    /// </summary>
    public sealed class Drops_月之花吻蜘蛛_49351450 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/月之花吻蜘蛛");


            registry.Drops.Register(table);
        }
    }
}
