using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/骷髅弓箭手0.txt
    /// Key：Drops/骷髅弓箭手0
    /// </summary>
    public sealed class Drops_骷髅弓箭手0_5bdf1132 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/骷髅弓箭手0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(1, 6000u));
            table.Drops.Add(DropEntryDefinition.Item(1, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(1, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(3, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(3, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(2, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(6, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(20, "回城卷"));
            table.Drops.Add(DropEntryDefinition.Item(1, "骨头"));
            table.Drops.Add(DropEntryDefinition.Item(2, "大骨头"));
            table.Drops.Add(DropEntryDefinition.Item(40, "准确珠"));
            table.Drops.Add(DropEntryDefinition.Item(40, "避魂珠"));
            table.Drops.Add(DropEntryDefinition.Item(8, "金戒指"));
            table.Drops.Add(DropEntryDefinition.Item(6, "骷髅戒指"));
            table.Drops.Add(DropEntryDefinition.Item(11, "珊瑚戒指"));
            table.Drops.Add(DropEntryDefinition.Item(10, "降妖除魔戒指"));
            table.Drops.Add(DropEntryDefinition.Item(50, "虎威戒指"));
            table.Drops.Add(DropEntryDefinition.Item(50, "魔鬼戒指"));
            table.Drops.Add(DropEntryDefinition.Item(50, "雪玉戒指"));
            table.Drops.Add(DropEntryDefinition.Item(30, "魔法手镯"));
            table.Drops.Add(DropEntryDefinition.Item(6, "金手镯"));
            table.Drops.Add(DropEntryDefinition.Item(4, "坚固手套"));
            table.Drops.Add(DropEntryDefinition.Item(30, "思贝尔手镯"));
            table.Drops.Add(DropEntryDefinition.Item(40, "雪玉手镯"));
            table.Drops.Add(DropEntryDefinition.Item(40, "魔鬼手镯"));
            table.Drops.Add(DropEntryDefinition.Item(60, "精钢手镯"));
            table.Drops.Add(DropEntryDefinition.Item(6, "死神手套"));
            table.Drops.Add(DropEntryDefinition.Item(8, "蓝翡翠项链"));
            table.Drops.Add(DropEntryDefinition.Item(8, "竹笛"));
            table.Drops.Add(DropEntryDefinition.Item(8, "放大镜"));
            table.Drops.Add(DropEntryDefinition.Item(12, "骷髅头盔"));
            table.Drops.Add(DropEntryDefinition.Item(10, "道士头盔"));
            table.Drops.Add(DropEntryDefinition.Item(2, "雪白骷髅骨", questRequired: true));

            registry.Drops.Register(table);
        }
    }
}
