using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/白野猪0.txt
    /// Key：Drops/白野猪0
    /// </summary>
    public sealed class Drops_白野猪0_945ea048 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/白野猪0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 3500u));
            table.Drops.Add(DropEntryDefinition.Item(2, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(2, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(2, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(2, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(2, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(2, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(2, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(2, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(2, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(2, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(1, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(1, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(1, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(1, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(2, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(2, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(2, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(2, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(2, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(2, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(2, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(1, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(1, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(1, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(1, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(1, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(2, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(2, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(2, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(10, "白线"));
            table.Drops.Add(DropEntryDefinition.Item(15, "白线"));

            registry.Drops.Register(table);
        }
    }
}
