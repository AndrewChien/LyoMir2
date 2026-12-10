using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/邪恶钳虫1.txt
    /// Key：Drops/邪恶钳虫1
    /// </summary>
    public sealed class Drops_邪恶钳虫1_fac031d7 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/邪恶钳虫1");

            table.Drops.Add(DropEntryDefinition.Item(100, "神秘头盔"));
            table.Drops.Add(DropEntryDefinition.Item(100, "神秘手镯"));
            table.Drops.Add(DropEntryDefinition.Item(100, "神秘戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "神水"));

            registry.Drops.Register(table);
        }
    }
}
