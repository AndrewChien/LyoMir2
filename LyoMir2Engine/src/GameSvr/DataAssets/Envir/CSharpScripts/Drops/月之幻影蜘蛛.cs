using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/月之幻影蜘蛛.txt
    /// Key：Drops/月之幻影蜘蛛
    /// </summary>
    public sealed class Drops_月之幻影蜘蛛_f36c97da : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/月之幻影蜘蛛");


            registry.Drops.Register(table);
        }
    }
}
