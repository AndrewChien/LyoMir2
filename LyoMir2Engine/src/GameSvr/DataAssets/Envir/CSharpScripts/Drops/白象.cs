using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/白象.txt
    /// Key：Drops/白象
    /// </summary>
    public sealed class Drops_白象_24e50ef2 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/白象");

            table.Drops.Add(DropEntryDefinition.GoldDrop(15, 2500u));
            table.Drops.Add(DropEntryDefinition.Item(15, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(15, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(25, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(50, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(40, "大骨头"));
            table.Drops.Add(DropEntryDefinition.Item(30, "猛犸白象皮"));

            registry.Drops.Register(table);
        }
    }
}
