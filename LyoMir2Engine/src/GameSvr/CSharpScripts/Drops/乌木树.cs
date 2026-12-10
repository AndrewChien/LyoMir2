using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/乌木树.txt
    /// Key：Drops/乌木树
    /// </summary>
    public sealed class Drops_乌木树_c5f660c1 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/乌木树");

            table.Drops.Add(DropEntryDefinition.Item(1, "乌木果实"));
            table.Drops.Add(DropEntryDefinition.Item(1, "乌木果实"));
            table.Drops.Add(DropEntryDefinition.Item(2, "乌木果实"));
            table.Drops.Add(DropEntryDefinition.Item(2, "乌木果实"));
            table.Drops.Add(DropEntryDefinition.Item(2, "乌木果实"));
            table.Drops.Add(DropEntryDefinition.Item(3, "乌木果实"));
            table.Drops.Add(DropEntryDefinition.Item(3, "乌木果实"));
            table.Drops.Add(DropEntryDefinition.Item(4, "乌木果实"));
            table.Drops.Add(DropEntryDefinition.Item(4, "乌木果实"));
            table.Drops.Add(DropEntryDefinition.Item(10, "木材"));
            table.Drops.Add(DropEntryDefinition.Item(20, "木材"));
            table.Drops.Add(DropEntryDefinition.Item(4, "乌木果实", questRequired: true));

            registry.Drops.Register(table);
        }
    }
}
