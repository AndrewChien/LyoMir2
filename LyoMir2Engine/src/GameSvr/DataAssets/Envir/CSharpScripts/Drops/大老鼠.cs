using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/大老鼠.txt
    /// Key：Drops/大老鼠
    /// </summary>
    public sealed class Drops_大老鼠_1db17934 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/大老鼠");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 350u));
            table.Drops.Add(DropEntryDefinition.Item(160, "破魂"));
            table.Drops.Add(DropEntryDefinition.Item(160, "斩马刀"));
            table.Drops.Add(DropEntryDefinition.Item(160, "偃月"));
            table.Drops.Add(DropEntryDefinition.Item(160, "降魔"));
            table.Drops.Add(DropEntryDefinition.Item(160, "墨铁刀"));
            table.Drops.Add(DropEntryDefinition.Item(500, "修罗"));
            table.Drops.Add(DropEntryDefinition.Item(500, "凝霜"));
            table.Drops.Add(DropEntryDefinition.Item(6000, "炼狱"));
            table.Drops.Add(DropEntryDefinition.Item(6000, "魔杖"));
            table.Drops.Add(DropEntryDefinition.Item(6000, "银蛇"));
            table.Drops.Add(DropEntryDefinition.Item(6000, "双极刀"));
            table.Drops.Add(DropEntryDefinition.Item(800, "重盔甲(男)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "重盔甲(女)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "魔法长袍(男)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "魔法长袍(女)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "灵魂战衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "灵魂战衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "残影魔衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "残影魔衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(400, "骷髅头盔"));
            table.Drops.Add(DropEntryDefinition.Item(400, "道士头盔"));
            table.Drops.Add(DropEntryDefinition.Item(100, "灯笼项链"));
            table.Drops.Add(DropEntryDefinition.Item(100, "白色虎齿项链"));
            table.Drops.Add(DropEntryDefinition.Item(100, "白金项链"));
            table.Drops.Add(DropEntryDefinition.Item(150, "蓝翡翠项链"));
            table.Drops.Add(DropEntryDefinition.Item(150, "放大镜"));
            table.Drops.Add(DropEntryDefinition.Item(150, "竹笛"));
            table.Drops.Add(DropEntryDefinition.Item(100, "尽力手镯"));
            table.Drops.Add(DropEntryDefinition.Item(100, "魔法手镯"));
            table.Drops.Add(DropEntryDefinition.Item(100, "坚固手套"));
            table.Drops.Add(DropEntryDefinition.Item(150, "黑檀手镯"));
            table.Drops.Add(DropEntryDefinition.Item(150, "道士手镯"));
            table.Drops.Add(DropEntryDefinition.Item(150, "死神手套"));
            table.Drops.Add(DropEntryDefinition.Item(150, "金手镯"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "幽灵手套"));
            table.Drops.Add(DropEntryDefinition.Item(20000, "阎罗手套"));
            table.Drops.Add(DropEntryDefinition.Item(100, "黑色水晶戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "蛇眼戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "珍珠戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "金戒指"));
            table.Drops.Add(DropEntryDefinition.Item(150, "骷髅戒指"));
            table.Drops.Add(DropEntryDefinition.Item(150, "生铁戒指"));
            table.Drops.Add(DropEntryDefinition.Item(150, "魅力戒指"));
            table.Drops.Add(DropEntryDefinition.Item(150, "道德戒指"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "降妖除魔戒指"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "珊瑚戒指"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "狂风戒指"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "赤燐石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "木青石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "芷心石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "晴岚石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "青云石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "绿魔石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(6, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(6, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(6, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(6, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(50, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(100, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "万年雪霜"));
            table.Drops.Add(DropEntryDefinition.Item(200, "疾风药水"));
            table.Drops.Add(DropEntryDefinition.Item(10, "颚骨"));

            registry.Drops.Register(table);
        }
    }
}
