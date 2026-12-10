using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/蝎蛇.txt
    /// Key：Drops/蝎蛇
    /// </summary>
    public sealed class Drops_蝎蛇_69c6f267 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/蝎蛇");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 500u));
            table.Drops.Add(DropEntryDefinition.Item(160, "破魂"));
            table.Drops.Add(DropEntryDefinition.Item(160, "斩马刀"));
            table.Drops.Add(DropEntryDefinition.Item(160, "偃月"));
            table.Drops.Add(DropEntryDefinition.Item(160, "降魔"));
            table.Drops.Add(DropEntryDefinition.Item(160, "墨铁刀"));
            table.Drops.Add(DropEntryDefinition.Item(300, "修罗"));
            table.Drops.Add(DropEntryDefinition.Item(600, "凝霜"));
            table.Drops.Add(DropEntryDefinition.Item(8000, "炼狱"));
            table.Drops.Add(DropEntryDefinition.Item(8000, "魔杖"));
            table.Drops.Add(DropEntryDefinition.Item(8000, "银蛇"));
            table.Drops.Add(DropEntryDefinition.Item(8000, "双极刀"));
            table.Drops.Add(DropEntryDefinition.Item(600, "重盔甲(男)"));
            table.Drops.Add(DropEntryDefinition.Item(600, "重盔甲(女)"));
            table.Drops.Add(DropEntryDefinition.Item(600, "魔法长袍(男)"));
            table.Drops.Add(DropEntryDefinition.Item(600, "魔法长袍(女)"));
            table.Drops.Add(DropEntryDefinition.Item(600, "灵魂战衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(600, "灵魂战衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(600, "残影魔衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(600, "残影魔衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(3000, "骷髅头盔"));
            table.Drops.Add(DropEntryDefinition.Item(1500, "道士头盔"));
            table.Drops.Add(DropEntryDefinition.Item(200, "灯笼项链"));
            table.Drops.Add(DropEntryDefinition.Item(200, "白色虎齿项链"));
            table.Drops.Add(DropEntryDefinition.Item(200, "铂金项链"));
            table.Drops.Add(DropEntryDefinition.Item(400, "蓝翡翠项链"));
            table.Drops.Add(DropEntryDefinition.Item(400, "放大镜"));
            table.Drops.Add(DropEntryDefinition.Item(400, "竹笛"));
            table.Drops.Add(DropEntryDefinition.Item(160, "尽力手镯"));
            table.Drops.Add(DropEntryDefinition.Item(160, "魔法手镯"));
            table.Drops.Add(DropEntryDefinition.Item(160, "坚固手套"));
            table.Drops.Add(DropEntryDefinition.Item(300, "黑檀手镯"));
            table.Drops.Add(DropEntryDefinition.Item(300, "道士手镯"));
            table.Drops.Add(DropEntryDefinition.Item(300, "死神手套"));
            table.Drops.Add(DropEntryDefinition.Item(200, "金手镯"));
            table.Drops.Add(DropEntryDefinition.Item(160, "黑色水晶戒指"));
            table.Drops.Add(DropEntryDefinition.Item(160, "蛇眼戒指"));
            table.Drops.Add(DropEntryDefinition.Item(160, "珍珠戒指"));
            table.Drops.Add(DropEntryDefinition.Item(200, "金戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "生铁戒指"));
            table.Drops.Add(DropEntryDefinition.Item(300, "骷髅戒指"));
            table.Drops.Add(DropEntryDefinition.Item(200, "魅力戒指"));
            table.Drops.Add(DropEntryDefinition.Item(200, "道德戒指"));
            table.Drops.Add(DropEntryDefinition.Item(900, "降妖除魔戒指"));
            table.Drops.Add(DropEntryDefinition.Item(900, "珊瑚戒指"));
            table.Drops.Add(DropEntryDefinition.Item(4000, "狂风戒指"));
            table.Drops.Add(DropEntryDefinition.Item(20, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(30, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(200, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(600, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(400, "万年雪霜"));
            table.Drops.Add(DropEntryDefinition.Item(35, "虫壳"));
            table.Drops.Add(DropEntryDefinition.Item(1600, "双龙斩"));
            table.Drops.Add(DropEntryDefinition.Item(2400, "灭天火"));
            table.Drops.Add(DropEntryDefinition.Item(1500, "无极真气"));
            table.Drops.Add(DropEntryDefinition.Item(1500, "捕缚术"));

            registry.Drops.Register(table);
        }
    }
}
