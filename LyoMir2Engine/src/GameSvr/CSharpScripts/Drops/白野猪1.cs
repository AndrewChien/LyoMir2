using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/白野猪1.txt
    /// Key：Drops/白野猪1
    /// </summary>
    public sealed class Drops_白野猪1_ed7d85ce : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/白野猪1");

            table.Drops.Add(DropEntryDefinition.Item(100, "神秘戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "神秘手镯"));
            table.Drops.Add(DropEntryDefinition.Item(100, "神秘头盔"));

            registry.Drops.Register(table);
        }
    }
}
