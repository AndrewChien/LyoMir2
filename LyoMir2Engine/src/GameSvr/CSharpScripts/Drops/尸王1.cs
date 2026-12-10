using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/尸王1.txt
    /// Key：Drops/尸王1
    /// </summary>
    public sealed class Drops_尸王1_b6a22575 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/尸王1");

            table.Drops.Add(DropEntryDefinition.Item(100, "神秘头盔"));
            table.Drops.Add(DropEntryDefinition.Item(100, "神秘手镯"));
            table.Drops.Add(DropEntryDefinition.Item(100, "神秘戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "神水"));

            registry.Drops.Register(table);
        }
    }
}
