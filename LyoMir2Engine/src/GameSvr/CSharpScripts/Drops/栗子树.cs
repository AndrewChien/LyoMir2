using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/栗子树.txt
    /// Key：Drops/栗子树
    /// </summary>
    public sealed class Drops_栗子树_0a30409e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/栗子树");

            table.Drops.Add(DropEntryDefinition.Item(2, "棕栗子"));
            table.Drops.Add(DropEntryDefinition.Item(2, "棕栗子"));
            table.Drops.Add(DropEntryDefinition.Item(4, "棕栗子"));
            table.Drops.Add(DropEntryDefinition.Item(4, "铜栗子"));
            table.Drops.Add(DropEntryDefinition.Item(4, "铜栗子"));
            table.Drops.Add(DropEntryDefinition.Item(8, "银栗子"));
            table.Drops.Add(DropEntryDefinition.Item(8, "银栗子"));
            table.Drops.Add(DropEntryDefinition.Item(2, "金栗子"));
            table.Drops.Add(DropEntryDefinition.Item(2, "金栗子"));
            table.Drops.Add(DropEntryDefinition.Item(10, "木材"));
            table.Drops.Add(DropEntryDefinition.Item(20, "木材"));

            registry.Drops.Register(table);
        }
    }
}
