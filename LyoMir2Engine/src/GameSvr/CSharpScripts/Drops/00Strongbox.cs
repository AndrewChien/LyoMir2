using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/00Strongbox.txt
    /// Key：Drops/00Strongbox
    /// </summary>
    public sealed class Drops_00Strongbox_1567c109 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/00Strongbox");

            table.Drops.Add(DropEntryDefinition.Item(100, "奇异药水0"));
            table.Drops.Add(DropEntryDefinition.Item(100, "奇异药水1"));
            table.Drops.Add(DropEntryDefinition.Item(10, "奇异药水2"));
            table.Drops.Add(DropEntryDefinition.Item(10, "奇异药水3"));
            table.Drops.Add(DropEntryDefinition.Item(10, "奇异药水4"));
            table.Drops.Add(DropEntryDefinition.Item(10, "奇异药水5"));
            table.Drops.Add(DropEntryDefinition.Item(10, "奇异药水6"));

            registry.Drops.Register(table);
        }
    }
}
