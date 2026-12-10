using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/邪恶毒蛇1.txt
    /// Key：Drops/邪恶毒蛇1
    /// </summary>
    public sealed class Drops_邪恶毒蛇1_b466c194 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/邪恶毒蛇1");

            table.Drops.Add(DropEntryDefinition.Item(100, "神秘头盔"));
            table.Drops.Add(DropEntryDefinition.Item(100, "神秘手镯"));
            table.Drops.Add(DropEntryDefinition.Item(100, "神秘戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "神水"));

            registry.Drops.Register(table);
        }
    }
}
