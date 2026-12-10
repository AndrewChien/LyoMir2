using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代月之幻影蜘蛛.txt
    /// Key：Drops/古代月之幻影蜘蛛
    /// </summary>
    public sealed class Drops_古代月之幻影蜘蛛_e19e74d6 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代月之幻影蜘蛛");


            registry.Drops.Register(table);
        }
    }
}
