using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/鹿0.txt
    /// Key：Drops/鹿0
    /// </summary>
    public sealed class Drops_鹿0_71715811 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/鹿0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(1, 50u));
            table.Drops.Add(DropEntryDefinition.Item(2, "肉"));
            table.Drops.Add(DropEntryDefinition.Item(8, "鹿肉"));
            table.Drops.Add(DropEntryDefinition.Item(3, "鹿肉", questRequired: true));

            registry.Drops.Register(table);
        }
    }
}
