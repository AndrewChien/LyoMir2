using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/巨型多角虫1.txt
    /// Key：Drops/巨型多角虫1
    /// </summary>
    public sealed class Drops_巨型多角虫1_2a1d70e4 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/巨型多角虫1");

            table.Drops.Add(DropEntryDefinition.Item(100, "神秘戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "神秘手镯"));
            table.Drops.Add(DropEntryDefinition.Item(100, "神秘头盔"));

            registry.Drops.Register(table);
        }
    }
}
