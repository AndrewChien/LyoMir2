using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/红野猪.txt
    /// Key：Drops/红野猪
    /// </summary>
    public sealed class Drops_红野猪_f8cdd1c2 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/红野猪");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 500u));
            table.Drops.Add(DropEntryDefinition.Item(160, "破魂"));
            table.Drops.Add(DropEntryDefinition.Item(160, "斩马刀"));
            table.Drops.Add(DropEntryDefinition.Item(160, "偃月"));
            table.Drops.Add(DropEntryDefinition.Item(160, "降魔"));
            table.Drops.Add(DropEntryDefinition.Item(160, "墨铁刀"));
            table.Drops.Add(DropEntryDefinition.Item(500, "修罗"));
            table.Drops.Add(DropEntryDefinition.Item(600, "凝霜"));
            table.Drops.Add(DropEntryDefinition.Item(8000, "炼狱"));
            table.Drops.Add(DropEntryDefinition.Item(8000, "魔杖"));
            table.Drops.Add(DropEntryDefinition.Item(8000, "银蛇"));
            table.Drops.Add(DropEntryDefinition.Item(8000, "双极刀"));
            table.Drops.Add(DropEntryDefinition.Item(800, "重盔甲(男)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "重盔甲(女)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "魔法长袍(男)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "魔法长袍(女)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "灵魂战衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "灵魂战衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "残影魔衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "残影魔衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(3000, "骷髅头盔"));
            table.Drops.Add(DropEntryDefinition.Item(1500, "道士头盔"));
            table.Drops.Add(DropEntryDefinition.Item(200, "灯笼项链"));
            table.Drops.Add(DropEntryDefinition.Item(200, "白色虎齿项链"));
            table.Drops.Add(DropEntryDefinition.Item(200, "白金项链"));
            table.Drops.Add(DropEntryDefinition.Item(400, "蓝翡翠项链"));
            table.Drops.Add(DropEntryDefinition.Item(400, "放大镜"));
            table.Drops.Add(DropEntryDefinition.Item(400, "竹笛"));
            table.Drops.Add(DropEntryDefinition.Item(200, "尽力手镯"));
            table.Drops.Add(DropEntryDefinition.Item(200, "魔法手镯"));
            table.Drops.Add(DropEntryDefinition.Item(200, "坚固手套"));
            table.Drops.Add(DropEntryDefinition.Item(200, "黑檀手镯"));
            table.Drops.Add(DropEntryDefinition.Item(200, "道士手镯"));
            table.Drops.Add(DropEntryDefinition.Item(300, "死神手套"));
            table.Drops.Add(DropEntryDefinition.Item(200, "金手镯"));
            table.Drops.Add(DropEntryDefinition.Item(4000, "幽灵手套"));
            table.Drops.Add(DropEntryDefinition.Item(200, "黑色水晶戒指"));
            table.Drops.Add(DropEntryDefinition.Item(200, "蛇眼戒指"));
            table.Drops.Add(DropEntryDefinition.Item(200, "珍珠戒指"));
            table.Drops.Add(DropEntryDefinition.Item(200, "金戒指"));
            table.Drops.Add(DropEntryDefinition.Item(300, "生铁戒指"));
            table.Drops.Add(DropEntryDefinition.Item(300, "骷髅戒指"));
            table.Drops.Add(DropEntryDefinition.Item(400, "魅力戒指"));
            table.Drops.Add(DropEntryDefinition.Item(400, "道德戒指"));
            table.Drops.Add(DropEntryDefinition.Item(1500, "降妖除魔戒指"));
            table.Drops.Add(DropEntryDefinition.Item(1500, "珊瑚戒指"));
            table.Drops.Add(DropEntryDefinition.Item(8000, "狂风戒指"));
            table.Drops.Add(DropEntryDefinition.Item(20, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(50, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(200, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(600, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(15, "红线"));
            table.Drops.Add(DropEntryDefinition.Item(2, "野猪牙", questRequired: true));

            registry.Drops.Register(table);
        }
    }
}
