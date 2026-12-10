using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/食人花.txt
    /// Key：Drops/食人花
    /// </summary>
    public sealed class Drops_食人花_91b67371 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/食人花");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 100u));
            table.Drops.Add(DropEntryDefinition.Item(2, "食人花树叶"));
            table.Drops.Add(DropEntryDefinition.Item(3, "食人花果实"));
            table.Drops.Add(DropEntryDefinition.Item(2, "食人花茎", questRequired: true));
            table.Drops.Add(DropEntryDefinition.Item(2, "食人花果实", questRequired: true));

            registry.Drops.Register(table);
        }
    }
}
