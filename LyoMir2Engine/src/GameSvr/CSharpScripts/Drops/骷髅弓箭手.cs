using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/骷髅弓箭手.txt
    /// Key：Drops/骷髅弓箭手
    /// </summary>
    public sealed class Drops_骷髅弓箭手_360730e6 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/骷髅弓箭手");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 600u));
            table.Drops.Add(DropEntryDefinition.Item(10, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(30, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(30, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(60, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(200, "回城卷"));
            table.Drops.Add(DropEntryDefinition.Item(10, "骨头"));
            table.Drops.Add(DropEntryDefinition.Item(20, "大骨头"));
            table.Drops.Add(DropEntryDefinition.Item(400, "准确珠"));
            table.Drops.Add(DropEntryDefinition.Item(400, "避魂珠"));
            table.Drops.Add(DropEntryDefinition.Item(80, "金戒指"));
            table.Drops.Add(DropEntryDefinition.Item(60, "骷髅戒指"));
            table.Drops.Add(DropEntryDefinition.Item(110, "珊瑚戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "降妖除魔戒指"));
            table.Drops.Add(DropEntryDefinition.Item(500, "虎威戒指"));
            table.Drops.Add(DropEntryDefinition.Item(500, "魔鬼戒指"));
            table.Drops.Add(DropEntryDefinition.Item(500, "雪玉戒指"));
            table.Drops.Add(DropEntryDefinition.Item(300, "魔法手镯"));
            table.Drops.Add(DropEntryDefinition.Item(60, "金手镯"));
            table.Drops.Add(DropEntryDefinition.Item(40, "坚固手套"));
            table.Drops.Add(DropEntryDefinition.Item(300, "思贝尔手镯"));
            table.Drops.Add(DropEntryDefinition.Item(400, "雪玉手镯"));
            table.Drops.Add(DropEntryDefinition.Item(400, "魔鬼手镯"));
            table.Drops.Add(DropEntryDefinition.Item(600, "精钢手镯"));
            table.Drops.Add(DropEntryDefinition.Item(60, "死神手套"));
            table.Drops.Add(DropEntryDefinition.Item(80, "蓝翡翠项链"));
            table.Drops.Add(DropEntryDefinition.Item(80, "竹笛"));
            table.Drops.Add(DropEntryDefinition.Item(80, "放大镜"));
            table.Drops.Add(DropEntryDefinition.Item(120, "骷髅头盔"));
            table.Drops.Add(DropEntryDefinition.Item(100, "道士头盔"));
            table.Drops.Add(DropEntryDefinition.Item(2, "雪白骷髅骨", questRequired: true));

            registry.Drops.Register(table);
        }
    }
}
