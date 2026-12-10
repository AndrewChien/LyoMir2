using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/鹿1.txt
    /// Key：Drops/鹿1
    /// </summary>
    public sealed class Drops_鹿1_42c0c0cc : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/鹿1");

            table.Drops.Add(DropEntryDefinition.GoldDrop(1, 500u));
            table.Drops.Add(DropEntryDefinition.Item(10, "鹿茸"));
            table.Drops.Add(DropEntryDefinition.Item(50, "鹿血"));
            table.Drops.Add(DropEntryDefinition.Item(2, "肉"));
            table.Drops.Add(DropEntryDefinition.Item(8, "鹿肉"));

            registry.Drops.Register(table);
        }
    }
}
