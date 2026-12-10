using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/炮弹蜘蛛.txt
    /// Key：Drops/炮弹蜘蛛
    /// </summary>
    public sealed class Drops_炮弹蜘蛛_f231be47 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/炮弹蜘蛛");


            registry.Drops.Register(table);
        }
    }
}
