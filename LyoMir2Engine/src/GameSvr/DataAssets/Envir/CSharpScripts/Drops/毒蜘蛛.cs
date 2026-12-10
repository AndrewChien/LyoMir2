using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/毒蜘蛛.txt
    /// Key：Drops/毒蜘蛛
    /// </summary>
    public sealed class Drops_毒蜘蛛_98d7aa24 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/毒蜘蛛");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 100u));
            table.Drops.Add(DropEntryDefinition.Item(3, "毒蜘蛛牙齿"));
            table.Drops.Add(DropEntryDefinition.Item(10, "蜘蛛网"));
            table.Drops.Add(DropEntryDefinition.Item(2, "毒药袋", questRequired: true));
            table.Drops.Add(DropEntryDefinition.Item(1, "网", questRequired: true));

            registry.Drops.Register(table);
        }
    }
}
