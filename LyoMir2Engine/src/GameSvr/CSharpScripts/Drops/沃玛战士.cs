using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/沃玛战士.txt
    /// Key：Drops/沃玛战士
    /// </summary>
    public sealed class Drops_沃玛战士_aebb9131 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/沃玛战士");

            table.Drops.Add(DropEntryDefinition.GoldDrop(30, 400u));
            table.Drops.Add(DropEntryDefinition.Item(150, "破魂"));
            table.Drops.Add(DropEntryDefinition.Item(150, "斩马刀"));
            table.Drops.Add(DropEntryDefinition.Item(150, "偃月"));
            table.Drops.Add(DropEntryDefinition.Item(150, "降魔"));
            table.Drops.Add(DropEntryDefinition.Item(150, "墨铁刀"));
            table.Drops.Add(DropEntryDefinition.Item(250, "修罗"));
            table.Drops.Add(DropEntryDefinition.Item(400, "凝霜"));
            table.Drops.Add(DropEntryDefinition.Item(10000, "火血匕"));
            table.Drops.Add(DropEntryDefinition.Item(1000000, "炼狱"));
            table.Drops.Add(DropEntryDefinition.Item(1000000, "魔杖"));
            table.Drops.Add(DropEntryDefinition.Item(1000000, "银蛇"));
            table.Drops.Add(DropEntryDefinition.Item(1000000, "双极刀"));
            table.Drops.Add(DropEntryDefinition.Item(400, "重盔甲(男)"));
            table.Drops.Add(DropEntryDefinition.Item(400, "重盔甲(女)"));
            table.Drops.Add(DropEntryDefinition.Item(400, "魔法长袍(男)"));
            table.Drops.Add(DropEntryDefinition.Item(400, "魔法长袍(女)"));
            table.Drops.Add(DropEntryDefinition.Item(400, "灵魂战衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(400, "灵魂战衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(400, "残影魔衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(400, "残影魔衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(250, "魔法头盔"));
            table.Drops.Add(DropEntryDefinition.Item(700, "金铜头盔"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "道士头盔"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "骷髅头盔"));
            table.Drops.Add(DropEntryDefinition.Item(4000, "金萤帽"));
            table.Drops.Add(DropEntryDefinition.Item(700, "灯笼项链"));
            table.Drops.Add(DropEntryDefinition.Item(700, "白色虎齿项链"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "避邪项链"));
            table.Drops.Add(DropEntryDefinition.Item(600, "白金项链"));
            table.Drops.Add(DropEntryDefinition.Item(1250, "蓝翡翠项链"));
            table.Drops.Add(DropEntryDefinition.Item(1250, "竹笛"));
            table.Drops.Add(DropEntryDefinition.Item(1250, "放大镜"));
            table.Drops.Add(DropEntryDefinition.Item(800, "坚固手套"));
            table.Drops.Add(DropEntryDefinition.Item(800, "魔法手镯"));
            table.Drops.Add(DropEntryDefinition.Item(900, "尽力手镯"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "道士手镯"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "黑檀手镯"));
            table.Drops.Add(DropEntryDefinition.Item(1400, "死神手套"));
            table.Drops.Add(DropEntryDefinition.Item(1500, "金手镯"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "黑色水晶戒指"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "蛇眼戒指"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "珍珠戒指"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "金戒指"));
            table.Drops.Add(DropEntryDefinition.Item(1250, "骷髅戒指"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "生铁戒指"));
            table.Drops.Add(DropEntryDefinition.Item(1500, "魅力戒指"));
            table.Drops.Add(DropEntryDefinition.Item(1500, "道德戒指"));
            table.Drops.Add(DropEntryDefinition.Item(2500, "青铜腰带"));
            table.Drops.Add(DropEntryDefinition.Item(30, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(30, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(70, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(70, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(50, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(100, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(150, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(500, "万年雪霜"));
            table.Drops.Add(DropEntryDefinition.Item(150, "沃玛之心"));

            registry.Drops.Register(table);
        }
    }
}
