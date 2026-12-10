using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/大老鼠0.txt
    /// Key：Drops/大老鼠0
    /// </summary>
    public sealed class Drops_大老鼠0_d37eb5e9 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/大老鼠0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(1, 3500u));
            table.Drops.Add(DropEntryDefinition.Item(16, "破魂"));
            table.Drops.Add(DropEntryDefinition.Item(16, "斩马刀"));
            table.Drops.Add(DropEntryDefinition.Item(16, "偃月"));
            table.Drops.Add(DropEntryDefinition.Item(16, "降魔"));
            table.Drops.Add(DropEntryDefinition.Item(16, "墨铁刀"));
            table.Drops.Add(DropEntryDefinition.Item(50, "修罗"));
            table.Drops.Add(DropEntryDefinition.Item(50, "凝霜"));
            table.Drops.Add(DropEntryDefinition.Item(600, "炼狱"));
            table.Drops.Add(DropEntryDefinition.Item(600, "魔杖"));
            table.Drops.Add(DropEntryDefinition.Item(600, "银蛇"));
            table.Drops.Add(DropEntryDefinition.Item(600, "双极刀"));
            table.Drops.Add(DropEntryDefinition.Item(80, "重盔甲(男)"));
            table.Drops.Add(DropEntryDefinition.Item(80, "重盔甲(女)"));
            table.Drops.Add(DropEntryDefinition.Item(80, "魔法长袍(男)"));
            table.Drops.Add(DropEntryDefinition.Item(80, "魔法长袍(女)"));
            table.Drops.Add(DropEntryDefinition.Item(80, "灵魂战衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(80, "灵魂战衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(80, "残影魔衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(80, "残影魔衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(40, "骷髅头盔"));
            table.Drops.Add(DropEntryDefinition.Item(40, "道士头盔"));
            table.Drops.Add(DropEntryDefinition.Item(10, "灯笼项链"));
            table.Drops.Add(DropEntryDefinition.Item(10, "白色虎齿项链"));
            table.Drops.Add(DropEntryDefinition.Item(10, "白金项链"));
            table.Drops.Add(DropEntryDefinition.Item(15, "蓝翡翠项链"));
            table.Drops.Add(DropEntryDefinition.Item(15, "放大镜"));
            table.Drops.Add(DropEntryDefinition.Item(15, "竹笛"));
            table.Drops.Add(DropEntryDefinition.Item(10, "尽力手镯"));
            table.Drops.Add(DropEntryDefinition.Item(10, "魔法手镯"));
            table.Drops.Add(DropEntryDefinition.Item(10, "坚固手套"));
            table.Drops.Add(DropEntryDefinition.Item(15, "黑檀手镯"));
            table.Drops.Add(DropEntryDefinition.Item(15, "道士手镯"));
            table.Drops.Add(DropEntryDefinition.Item(15, "死神手套"));
            table.Drops.Add(DropEntryDefinition.Item(15, "金手镯"));
            table.Drops.Add(DropEntryDefinition.Item(100, "幽灵手套"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "阎罗手套"));
            table.Drops.Add(DropEntryDefinition.Item(10, "黑色水晶戒指"));
            table.Drops.Add(DropEntryDefinition.Item(10, "蛇眼戒指"));
            table.Drops.Add(DropEntryDefinition.Item(10, "珍珠戒指"));
            table.Drops.Add(DropEntryDefinition.Item(10, "金戒指"));
            table.Drops.Add(DropEntryDefinition.Item(15, "骷髅戒指"));
            table.Drops.Add(DropEntryDefinition.Item(15, "生铁戒指"));
            table.Drops.Add(DropEntryDefinition.Item(15, "魅力戒指"));
            table.Drops.Add(DropEntryDefinition.Item(15, "道德戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "降妖除魔戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "珊瑚戒指"));
            table.Drops.Add(DropEntryDefinition.Item(200, "狂风戒指"));
            table.Drops.Add(DropEntryDefinition.Item(200, "赤燐石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(200, "木青石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(200, "芷心石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(200, "晴岚石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(200, "青云石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(200, "绿魔石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(6, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(6, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(6, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(6, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(50, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(100, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(100, "万年雪霜"));
            table.Drops.Add(DropEntryDefinition.Item(200, "疾风药水"));
            table.Drops.Add(DropEntryDefinition.Item(10, "颚骨"));

            registry.Drops.Register(table);
        }
    }
}
