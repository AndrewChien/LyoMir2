using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/炸弹蜘蛛.txt
    /// Key：Drops/炸弹蜘蛛
    /// </summary>
    public sealed class Drops_炸弹蜘蛛_590d2288 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/炸弹蜘蛛");


            registry.Drops.Register(table);
        }
    }
}
