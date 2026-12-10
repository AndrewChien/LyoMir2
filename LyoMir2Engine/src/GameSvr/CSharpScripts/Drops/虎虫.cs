using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/虎虫.txt
    /// Key：Drops/虎虫
    /// </summary>
    public sealed class Drops_虎虫_14e8b8cf : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/虎虫");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 2000u));
            table.Drops.Add(DropEntryDefinition.Item(100, "魔鬼项链"));
            table.Drops.Add(DropEntryDefinition.Item(100, "琥珀项链"));
            table.Drops.Add(DropEntryDefinition.Item(100, "凤凰明珠"));
            table.Drops.Add(DropEntryDefinition.Item(300, "蓝水晶项链"));
            table.Drops.Add(DropEntryDefinition.Item(300, "斗士项链"));
            table.Drops.Add(DropEntryDefinition.Item(1200, "青雷项链"));
            table.Drops.Add(DropEntryDefinition.Item(1200, "灵力项链"));
            table.Drops.Add(DropEntryDefinition.Item(1200, "紫晶项链"));
            table.Drops.Add(DropEntryDefinition.Item(100, "灯笼项链"));
            table.Drops.Add(DropEntryDefinition.Item(200, "蓝翡翠项链"));
            table.Drops.Add(DropEntryDefinition.Item(200, "竹笛"));
            table.Drops.Add(DropEntryDefinition.Item(200, "放大镜"));
            table.Drops.Add(DropEntryDefinition.Item(110, "尽力手镯"));
            table.Drops.Add(DropEntryDefinition.Item(100, "黑檀手镯"));
            table.Drops.Add(DropEntryDefinition.Item(100, "道士手镯"));
            table.Drops.Add(DropEntryDefinition.Item(80, "魔法手镯"));
            table.Drops.Add(DropEntryDefinition.Item(80, "坚固手套"));
            table.Drops.Add(DropEntryDefinition.Item(200, "金手镯"));
            table.Drops.Add(DropEntryDefinition.Item(400, "死神手套"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "黑铁手镯"));
            table.Drops.Add(DropEntryDefinition.Item(60, "黑色水晶戒指"));
            table.Drops.Add(DropEntryDefinition.Item(60, "蛇眼戒指"));
            table.Drops.Add(DropEntryDefinition.Item(60, "珍珠戒指"));
            table.Drops.Add(DropEntryDefinition.Item(55, "金戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "魅力戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "道德戒指"));
            table.Drops.Add(DropEntryDefinition.Item(200, "骷髅戒指"));
            table.Drops.Add(DropEntryDefinition.Item(10, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(25, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(25, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(55, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(100, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(100, "破坏药水"));
            table.Drops.Add(DropEntryDefinition.Item(100, "道力药水"));
            table.Drops.Add(DropEntryDefinition.Item(100, "道力药水"));
            table.Drops.Add(DropEntryDefinition.Item(25, "虫腿"));
            table.Drops.Add(DropEntryDefinition.Item(30, "虫眼"));
            table.Drops.Add(DropEntryDefinition.Item(45, "颚骨"));
            table.Drops.Add(DropEntryDefinition.Item(100, "战神油"));
            table.Drops.Add(DropEntryDefinition.Item(50, "修复油"));
            table.Drops.Add(DropEntryDefinition.Item(2, "解毒剂", questRequired: true));
            table.Drops.Add(DropEntryDefinition.Item(2, "采药手套", questRequired: true));
            table.Drops.Add(DropEntryDefinition.Item(2, "采药工具", questRequired: true));
            table.Drops.Add(DropEntryDefinition.Item(2, "绿草药", questRequired: true));

            registry.Drops.Register(table);
        }
    }
}
