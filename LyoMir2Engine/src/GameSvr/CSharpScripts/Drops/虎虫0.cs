using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/虎虫0.txt
    /// Key：Drops/虎虫0
    /// </summary>
    public sealed class Drops_虎虫0_d58a77ac : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/虎虫0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(1, 2000u));
            table.Drops.Add(DropEntryDefinition.Item(10, "魔鬼项链"));
            table.Drops.Add(DropEntryDefinition.Item(10, "琥珀项链"));
            table.Drops.Add(DropEntryDefinition.Item(10, "凤凰明珠"));
            table.Drops.Add(DropEntryDefinition.Item(30, "蓝水晶项链"));
            table.Drops.Add(DropEntryDefinition.Item(30, "斗士项链"));
            table.Drops.Add(DropEntryDefinition.Item(120, "青雷项链"));
            table.Drops.Add(DropEntryDefinition.Item(120, "灵力项链"));
            table.Drops.Add(DropEntryDefinition.Item(120, "紫晶项链"));
            table.Drops.Add(DropEntryDefinition.Item(10, "灯笼项链"));
            table.Drops.Add(DropEntryDefinition.Item(20, "蓝翡翠项链"));
            table.Drops.Add(DropEntryDefinition.Item(20, "竹笛"));
            table.Drops.Add(DropEntryDefinition.Item(20, "放大镜"));
            table.Drops.Add(DropEntryDefinition.Item(11, "尽力手镯"));
            table.Drops.Add(DropEntryDefinition.Item(10, "黑檀手镯"));
            table.Drops.Add(DropEntryDefinition.Item(10, "道士手镯"));
            table.Drops.Add(DropEntryDefinition.Item(8, "魔法手镯"));
            table.Drops.Add(DropEntryDefinition.Item(8, "坚固手套"));
            table.Drops.Add(DropEntryDefinition.Item(20, "金手镯"));
            table.Drops.Add(DropEntryDefinition.Item(40, "死神手套"));
            table.Drops.Add(DropEntryDefinition.Item(100, "黑铁手镯"));
            table.Drops.Add(DropEntryDefinition.Item(6, "黑色水晶戒指"));
            table.Drops.Add(DropEntryDefinition.Item(6, "蛇眼戒指"));
            table.Drops.Add(DropEntryDefinition.Item(6, "珍珠戒指"));
            table.Drops.Add(DropEntryDefinition.Item(5, "金戒指"));
            table.Drops.Add(DropEntryDefinition.Item(10, "魅力戒指"));
            table.Drops.Add(DropEntryDefinition.Item(10, "道德戒指"));
            table.Drops.Add(DropEntryDefinition.Item(20, "骷髅戒指"));
            table.Drops.Add(DropEntryDefinition.Item(1, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(1, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(2, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(2, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(2, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(2, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(5, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(10, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(10, "破坏药水"));
            table.Drops.Add(DropEntryDefinition.Item(10, "道力药水"));
            table.Drops.Add(DropEntryDefinition.Item(10, "道力药水"));
            table.Drops.Add(DropEntryDefinition.Item(2, "虫腿"));
            table.Drops.Add(DropEntryDefinition.Item(3, "虫眼"));
            table.Drops.Add(DropEntryDefinition.Item(4, "颚骨"));
            table.Drops.Add(DropEntryDefinition.Item(10, "战神油"));
            table.Drops.Add(DropEntryDefinition.Item(5, "修复油"));
            table.Drops.Add(DropEntryDefinition.Item(2, "解毒剂", questRequired: true));
            table.Drops.Add(DropEntryDefinition.Item(2, "采药手套", questRequired: true));
            table.Drops.Add(DropEntryDefinition.Item(2, "采药工具", questRequired: true));
            table.Drops.Add(DropEntryDefinition.Item(2, "绿草药", questRequired: true));

            registry.Drops.Register(table);
        }
    }
}
