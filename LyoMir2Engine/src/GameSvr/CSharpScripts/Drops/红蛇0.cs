using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/红蛇0.txt
    /// Key：Drops/红蛇0
    /// </summary>
    public sealed class Drops_红蛇0_44810b82 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/红蛇0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(5, 2000u));
            table.Drops.Add(DropEntryDefinition.Item(6, "木剑"));
            table.Drops.Add(DropEntryDefinition.Item(6, "虎牙刀"));
            table.Drops.Add(DropEntryDefinition.Item(9, "匕首"));
            table.Drops.Add(DropEntryDefinition.Item(9, "乌木剑"));
            table.Drops.Add(DropEntryDefinition.Item(10, "青铜剑"));
            table.Drops.Add(DropEntryDefinition.Item(10, "暴虎刀"));
            table.Drops.Add(DropEntryDefinition.Item(12, "铁剑"));
            table.Drops.Add(DropEntryDefinition.Item(22, "短剑"));
            table.Drops.Add(DropEntryDefinition.Item(10, "布衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "布衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(30, "轻型盔甲(男)"));
            table.Drops.Add(DropEntryDefinition.Item(30, "轻型盔甲(女)"));
            table.Drops.Add(DropEntryDefinition.Item(15, "青铜头盔"));
            table.Drops.Add(DropEntryDefinition.Item(20, "魔法头盔"));
            table.Drops.Add(DropEntryDefinition.Item(6, "金项链"));
            table.Drops.Add(DropEntryDefinition.Item(8, "传统项链"));
            table.Drops.Add(DropEntryDefinition.Item(20, "黑色水晶项链"));
            table.Drops.Add(DropEntryDefinition.Item(20, "黑檀项链"));
            table.Drops.Add(DropEntryDefinition.Item(20, "黄色水晶项链"));
            table.Drops.Add(DropEntryDefinition.Item(8, "铁手镯"));
            table.Drops.Add(DropEntryDefinition.Item(30, "小手镯"));
            table.Drops.Add(DropEntryDefinition.Item(30, "皮制手套"));
            table.Drops.Add(DropEntryDefinition.Item(40, "银手镯"));
            table.Drops.Add(DropEntryDefinition.Item(40, "钢手镯"));
            table.Drops.Add(DropEntryDefinition.Item(40, "大手镯"));
            table.Drops.Add(DropEntryDefinition.Item(6, "古铜戒指"));
            table.Drops.Add(DropEntryDefinition.Item(11, "牛角戒指"));
            table.Drops.Add(DropEntryDefinition.Item(11, "六角戒指"));
            table.Drops.Add(DropEntryDefinition.Item(11, "玻璃戒指"));
            table.Drops.Add(DropEntryDefinition.Item(20, "蓝色水晶戒指"));
            table.Drops.Add(DropEntryDefinition.Item(6, "体力恢复药"));
            table.Drops.Add(DropEntryDefinition.Item(6, "魔力恢复药"));
            table.Drops.Add(DropEntryDefinition.Item(10, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(6, "体力恢复药"));
            table.Drops.Add(DropEntryDefinition.Item(6, "魔力恢复药"));
            table.Drops.Add(DropEntryDefinition.Item(10, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(6, "体力恢复药"));
            table.Drops.Add(DropEntryDefinition.Item(6, "魔力恢复药"));
            table.Drops.Add(DropEntryDefinition.Item(10, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(50, "战神油"));
            table.Drops.Add(DropEntryDefinition.Item(2, "蛇躯", questRequired: true));
            table.Drops.Add(DropEntryDefinition.Item(2, "红蛇牙", questRequired: true));

            registry.Drops.Register(table);
        }
    }
}
