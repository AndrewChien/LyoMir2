using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/食人花0.txt
    /// Key：Drops/食人花0
    /// </summary>
    public sealed class Drops_食人花0_56e59a3b : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/食人花0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 500u));
            table.Drops.Add(DropEntryDefinition.Item(3, "食人花树叶"));
            table.Drops.Add(DropEntryDefinition.Item(2, "食人花果实"));
            table.Drops.Add(DropEntryDefinition.Item(2, "食人花茎", questRequired: true));
            table.Drops.Add(DropEntryDefinition.Item(2, "食人花果实", questRequired: true));

            registry.Drops.Register(table);
        }
    }
}
