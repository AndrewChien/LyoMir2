using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/变异棉蜘蛛.txt
    /// Key：Drops/变异棉蜘蛛
    /// </summary>
    public sealed class Drops_变异棉蜘蛛_83d38808 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/变异棉蜘蛛");


            registry.Drops.Register(table);
        }
    }
}
