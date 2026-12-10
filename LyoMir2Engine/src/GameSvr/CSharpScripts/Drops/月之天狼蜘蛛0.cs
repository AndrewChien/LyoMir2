using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/月之天狼蜘蛛0.txt
    /// Key：Drops/月之天狼蜘蛛0
    /// </summary>
    public sealed class Drops_月之天狼蜘蛛0_a1a30dbc : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/月之天狼蜘蛛0");


            registry.Drops.Register(table);
        }
    }
}
