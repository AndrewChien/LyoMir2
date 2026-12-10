using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/水晶蜘蛛0.txt
    /// Key：Drops/水晶蜘蛛0
    /// </summary>
    public sealed class Drops_水晶蜘蛛0_b55ce67c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/水晶蜘蛛0");


            registry.Drops.Register(table);
        }
    }
}
