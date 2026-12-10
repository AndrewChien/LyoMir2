using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/蝎蛇0.txt
    /// Key：Drops/蝎蛇0
    /// </summary>
    public sealed class Drops_蝎蛇0_949d9a12 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/蝎蛇0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(1, 5000u));
            table.Drops.Add(DropEntryDefinition.Item(16, "破魂"));
            table.Drops.Add(DropEntryDefinition.Item(16, "斩马刀"));
            table.Drops.Add(DropEntryDefinition.Item(16, "偃月"));
            table.Drops.Add(DropEntryDefinition.Item(16, "降魔"));
            table.Drops.Add(DropEntryDefinition.Item(16, "墨铁刀"));
            table.Drops.Add(DropEntryDefinition.Item(30, "修罗"));
            table.Drops.Add(DropEntryDefinition.Item(60, "凝霜"));
            table.Drops.Add(DropEntryDefinition.Item(800, "炼狱"));
            table.Drops.Add(DropEntryDefinition.Item(800, "魔杖"));
            table.Drops.Add(DropEntryDefinition.Item(800, "银蛇"));
            table.Drops.Add(DropEntryDefinition.Item(800, "双极刀"));
            table.Drops.Add(DropEntryDefinition.Item(60, "重盔甲(男)"));
            table.Drops.Add(DropEntryDefinition.Item(60, "重盔甲(女)"));
            table.Drops.Add(DropEntryDefinition.Item(60, "魔法长袍(男)"));
            table.Drops.Add(DropEntryDefinition.Item(60, "魔法长袍(女)"));
            table.Drops.Add(DropEntryDefinition.Item(60, "灵魂战衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(60, "灵魂战衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(60, "残影魔衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(60, "残影魔衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(300, "骷髅头盔"));
            table.Drops.Add(DropEntryDefinition.Item(150, "道士头盔"));
            table.Drops.Add(DropEntryDefinition.Item(20, "灯笼项链"));
            table.Drops.Add(DropEntryDefinition.Item(20, "白色虎齿项链"));
            table.Drops.Add(DropEntryDefinition.Item(20, "铂金项链"));
            table.Drops.Add(DropEntryDefinition.Item(40, "蓝翡翠项链"));
            table.Drops.Add(DropEntryDefinition.Item(40, "放大镜"));
            table.Drops.Add(DropEntryDefinition.Item(40, "竹笛"));
            table.Drops.Add(DropEntryDefinition.Item(16, "尽力手镯"));
            table.Drops.Add(DropEntryDefinition.Item(16, "魔法手镯"));
            table.Drops.Add(DropEntryDefinition.Item(16, "坚固手套"));
            table.Drops.Add(DropEntryDefinition.Item(30, "黑檀手镯"));
            table.Drops.Add(DropEntryDefinition.Item(30, "道士手镯"));
            table.Drops.Add(DropEntryDefinition.Item(30, "死神手套"));
            table.Drops.Add(DropEntryDefinition.Item(20, "金手镯"));
            table.Drops.Add(DropEntryDefinition.Item(16, "黑色水晶戒指"));
            table.Drops.Add(DropEntryDefinition.Item(16, "蛇眼戒指"));
            table.Drops.Add(DropEntryDefinition.Item(16, "珍珠戒指"));
            table.Drops.Add(DropEntryDefinition.Item(20, "金戒指"));
            table.Drops.Add(DropEntryDefinition.Item(10, "生铁戒指"));
            table.Drops.Add(DropEntryDefinition.Item(30, "骷髅戒指"));
            table.Drops.Add(DropEntryDefinition.Item(20, "魅力戒指"));
            table.Drops.Add(DropEntryDefinition.Item(20, "道德戒指"));
            table.Drops.Add(DropEntryDefinition.Item(90, "降妖除魔戒指"));
            table.Drops.Add(DropEntryDefinition.Item(90, "珊瑚戒指"));
            table.Drops.Add(DropEntryDefinition.Item(400, "狂风戒指"));
            table.Drops.Add(DropEntryDefinition.Item(2, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(2, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(3, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(20, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(60, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(40, "万年雪霜"));
            table.Drops.Add(DropEntryDefinition.Item(35, "虫壳"));
            table.Drops.Add(DropEntryDefinition.Item(160, "双龙斩"));
            table.Drops.Add(DropEntryDefinition.Item(240, "灭天火"));
            table.Drops.Add(DropEntryDefinition.Item(150, "无极真气"));
            table.Drops.Add(DropEntryDefinition.Item(150, "捕缚术"));

            registry.Drops.Register(table);
        }
    }
}
