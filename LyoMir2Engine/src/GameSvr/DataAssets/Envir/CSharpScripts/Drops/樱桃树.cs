using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/樱桃树.txt
    /// Key：Drops/樱桃树
    /// </summary>
    public sealed class Drops_樱桃树_c95f232f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/樱桃树");

            table.Drops.Add(DropEntryDefinition.Item(1, "樱桃"));
            table.Drops.Add(DropEntryDefinition.Item(1, "樱桃"));
            table.Drops.Add(DropEntryDefinition.Item(2, "樱桃"));
            table.Drops.Add(DropEntryDefinition.Item(2, "樱桃"));
            table.Drops.Add(DropEntryDefinition.Item(3, "樱桃"));
            table.Drops.Add(DropEntryDefinition.Item(3, "樱桃"));
            table.Drops.Add(DropEntryDefinition.Item(4, "樱桃"));
            table.Drops.Add(DropEntryDefinition.Item(4, "樱桃"));
            table.Drops.Add(DropEntryDefinition.Item(10, "木材"));
            table.Drops.Add(DropEntryDefinition.Item(20, "木材"));

            registry.Drops.Register(table);
        }
    }
}
