using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/祖玛雕像20.txt
    /// Key：Drops/祖玛雕像20
    /// </summary>
    public sealed class Drops_祖玛雕像20_52a75bc5 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/祖玛雕像20");

            table.Drops.Add(DropEntryDefinition.GoldDrop(1, 2000u));
            table.Drops.Add(DropEntryDefinition.Item(200, "灯笼项链"));
            table.Drops.Add(DropEntryDefinition.Item(200, "白色虎齿项链"));
            table.Drops.Add(DropEntryDefinition.Item(200, "白金项链"));
            table.Drops.Add(DropEntryDefinition.Item(300, "蓝翡翠项链"));
            table.Drops.Add(DropEntryDefinition.Item(300, "放大镜"));
            table.Drops.Add(DropEntryDefinition.Item(300, "竹笛"));
            table.Drops.Add(DropEntryDefinition.Item(200, "绿色项链"));
            table.Drops.Add(DropEntryDefinition.Item(200, "恶魔铃铛"));
            table.Drops.Add(DropEntryDefinition.Item(200, "灵魂项链"));
            table.Drops.Add(DropEntryDefinition.Item(160, "尽力手镯"));
            table.Drops.Add(DropEntryDefinition.Item(160, "魔法手镯"));
            table.Drops.Add(DropEntryDefinition.Item(160, "坚固手套"));
            table.Drops.Add(DropEntryDefinition.Item(300, "黑檀手镯"));
            table.Drops.Add(DropEntryDefinition.Item(300, "道士手镯"));
            table.Drops.Add(DropEntryDefinition.Item(300, "死神手套"));
            table.Drops.Add(DropEntryDefinition.Item(200, "金手镯"));
            table.Drops.Add(DropEntryDefinition.Item(80, "幽灵手套"));
            table.Drops.Add(DropEntryDefinition.Item(80, "阎罗手套"));
            table.Drops.Add(DropEntryDefinition.Item(80, "思贝尔手镯"));
            table.Drops.Add(DropEntryDefinition.Item(80, "三眼手镯"));
            table.Drops.Add(DropEntryDefinition.Item(160, "骑士手镯"));
            table.Drops.Add(DropEntryDefinition.Item(160, "龙之手镯"));
            table.Drops.Add(DropEntryDefinition.Item(160, "心灵手镯"));
            table.Drops.Add(DropEntryDefinition.Item(160, "黑色水晶戒指"));
            table.Drops.Add(DropEntryDefinition.Item(160, "蛇眼戒指"));
            table.Drops.Add(DropEntryDefinition.Item(160, "珍珠戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "生铁戒指"));
            table.Drops.Add(DropEntryDefinition.Item(200, "金戒指"));
            table.Drops.Add(DropEntryDefinition.Item(300, "骷髅戒指"));
            table.Drops.Add(DropEntryDefinition.Item(200, "魅力戒指"));
            table.Drops.Add(DropEntryDefinition.Item(200, "道德戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "龙之戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "红宝石戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "铂金戒指"));
            table.Drops.Add(DropEntryDefinition.Item(200, "力量戒指"));
            table.Drops.Add(DropEntryDefinition.Item(200, "泰坦戒指"));
            table.Drops.Add(DropEntryDefinition.Item(200, "紫碧螺"));
            table.Drops.Add(DropEntryDefinition.Item(1500, "降妖除魔戒指"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "狂风戒指"));
            table.Drops.Add(DropEntryDefinition.Item(2, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(2, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(2, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(2, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(5, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(5, "魔力恢复药(大)"));

            registry.Drops.Register(table);
        }
    }
}
