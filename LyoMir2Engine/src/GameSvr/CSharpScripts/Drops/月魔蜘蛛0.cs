using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/月魔蜘蛛0.txt
    /// Key：Drops/月魔蜘蛛0
    /// </summary>
    public sealed class Drops_月魔蜘蛛0_27c7c1da : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/月魔蜘蛛0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(1, 2000u));

            registry.Drops.Register(table);
        }
    }
}
