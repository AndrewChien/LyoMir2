using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/南瓜女巫0.txt
    /// Key：Drops/南瓜女巫0
    /// </summary>
    public sealed class Drops_南瓜女巫0_59f90a08 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/南瓜女巫0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 2000u));
            table.Drops.Add(DropEntryDefinition.Item(10, "青铜剑"));
            table.Drops.Add(DropEntryDefinition.Item(11, "青铜斧"));
            table.Drops.Add(DropEntryDefinition.Item(12, "短剑"));
            table.Drops.Add(DropEntryDefinition.Item(13, "匕首"));
            table.Drops.Add(DropEntryDefinition.Item(14, "铁剑"));
            table.Drops.Add(DropEntryDefinition.Item(20, "海魂"));
            table.Drops.Add(DropEntryDefinition.Item(21, "八荒"));
            table.Drops.Add(DropEntryDefinition.Item(22, "半月"));
            table.Drops.Add(DropEntryDefinition.Item(23, "音速刀"));
            table.Drops.Add(DropEntryDefinition.Item(24, "虎牙刀"));
            table.Drops.Add(DropEntryDefinition.Item(25, "猛虎刀"));
            table.Drops.Add(DropEntryDefinition.Item(26, "暴虎刀"));
            table.Drops.Add(DropEntryDefinition.Item(27, "革弓"));
            table.Drops.Add(DropEntryDefinition.Item(28, "铁弓"));
            table.Drops.Add(DropEntryDefinition.Item(29, "弩弓"));
            table.Drops.Add(DropEntryDefinition.Item(30, "杉木铁弓"));
            table.Drops.Add(DropEntryDefinition.Item(5, "布衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(5, "布衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "轻型盔甲(男)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "轻型盔甲(女)"));
            table.Drops.Add(DropEntryDefinition.Item(30, "南瓜头"));
            table.Drops.Add(DropEntryDefinition.Item(20, "灰色毒粉"));

            registry.Drops.Register(table);
        }
    }
}
