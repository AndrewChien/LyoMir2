using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/沃玛勇士0.txt
    /// Key：Drops/沃玛勇士0
    /// </summary>
    public sealed class Drops_沃玛勇士0_c30f897a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/沃玛勇士0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(3, 4000u));
            table.Drops.Add(DropEntryDefinition.Item(3, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(3, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(3, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(3, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(7, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(7, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(7, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(7, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(5, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(10, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(15, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(50, "万年雪霜"));
            table.Drops.Add(DropEntryDefinition.Item(40, "重盔甲(男)"));
            table.Drops.Add(DropEntryDefinition.Item(40, "重盔甲(女)"));
            table.Drops.Add(DropEntryDefinition.Item(40, "魔法长袍(男)"));
            table.Drops.Add(DropEntryDefinition.Item(40, "魔法长袍(女)"));
            table.Drops.Add(DropEntryDefinition.Item(40, "灵魂战衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(40, "灵魂战衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(40, "残影魔衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(40, "残影魔衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(25, "魔法头盔"));
            table.Drops.Add(DropEntryDefinition.Item(70, "金铜头盔"));
            table.Drops.Add(DropEntryDefinition.Item(100, "道士头盔"));
            table.Drops.Add(DropEntryDefinition.Item(100, "骷髅头盔"));
            table.Drops.Add(DropEntryDefinition.Item(400, "金萤帽"));
            table.Drops.Add(DropEntryDefinition.Item(15, "破魂"));
            table.Drops.Add(DropEntryDefinition.Item(15, "斩马刀"));
            table.Drops.Add(DropEntryDefinition.Item(15, "偃月"));
            table.Drops.Add(DropEntryDefinition.Item(15, "降魔"));
            table.Drops.Add(DropEntryDefinition.Item(15, "墨铁刀"));
            table.Drops.Add(DropEntryDefinition.Item(25, "修罗"));
            table.Drops.Add(DropEntryDefinition.Item(40, "凝霜"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "火血匕"));
            table.Drops.Add(DropEntryDefinition.Item(100000, "炼狱"));
            table.Drops.Add(DropEntryDefinition.Item(100000, "魔杖"));
            table.Drops.Add(DropEntryDefinition.Item(100000, "银蛇"));
            table.Drops.Add(DropEntryDefinition.Item(100000, "双极刀"));
            table.Drops.Add(DropEntryDefinition.Item(100, "黑色水晶戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "蛇眼戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "珍珠戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "金戒指"));
            table.Drops.Add(DropEntryDefinition.Item(125, "骷髅戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "生铁戒指"));
            table.Drops.Add(DropEntryDefinition.Item(150, "魅力戒指"));
            table.Drops.Add(DropEntryDefinition.Item(150, "道德戒指"));
            table.Drops.Add(DropEntryDefinition.Item(80, "坚固手套"));
            table.Drops.Add(DropEntryDefinition.Item(80, "魔法手镯"));
            table.Drops.Add(DropEntryDefinition.Item(90, "尽力手镯"));
            table.Drops.Add(DropEntryDefinition.Item(100, "道士手镯"));
            table.Drops.Add(DropEntryDefinition.Item(100, "黑檀手镯"));
            table.Drops.Add(DropEntryDefinition.Item(140, "死神手套"));
            table.Drops.Add(DropEntryDefinition.Item(150, "金手镯"));
            table.Drops.Add(DropEntryDefinition.Item(70, "灯笼项链"));
            table.Drops.Add(DropEntryDefinition.Item(70, "白色虎齿项链"));
            table.Drops.Add(DropEntryDefinition.Item(100, "避邪项链"));
            table.Drops.Add(DropEntryDefinition.Item(60, "白金项链"));
            table.Drops.Add(DropEntryDefinition.Item(125, "蓝翡翠项链"));
            table.Drops.Add(DropEntryDefinition.Item(125, "竹笛"));
            table.Drops.Add(DropEntryDefinition.Item(125, "放大镜"));
            table.Drops.Add(DropEntryDefinition.Item(250, "青铜腰带"));
            table.Drops.Add(DropEntryDefinition.Item(150, "沃玛之心"));

            registry.Drops.Register(table);
        }
    }
}
