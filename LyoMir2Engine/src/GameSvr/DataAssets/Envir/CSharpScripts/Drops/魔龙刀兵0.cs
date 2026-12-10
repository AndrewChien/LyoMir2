using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/魔龙刀兵0.txt
    /// Key：Drops/魔龙刀兵0
    /// </summary>
    public sealed class Drops_魔龙刀兵0_b5f5d964 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/魔龙刀兵0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(2, 5000u));
            table.Drops.Add(DropEntryDefinition.Item(1, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(1, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(2, "体力恢复药(特)"));
            table.Drops.Add(DropEntryDefinition.Item(2, "魔力恢复药(特)"));
            table.Drops.Add(DropEntryDefinition.Item(1, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(1, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(1, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(1, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(1, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(2, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(10, "道力药水"));
            table.Drops.Add(DropEntryDefinition.Item(10, "破坏药水"));
            table.Drops.Add(DropEntryDefinition.Item(10, "魔法药水"));
            table.Drops.Add(DropEntryDefinition.Item(10, "疾风药水"));
            table.Drops.Add(DropEntryDefinition.Item(100, "鬼面甲胄(男)"));
            table.Drops.Add(DropEntryDefinition.Item(100, "鬼面甲胄(女)"));
            table.Drops.Add(DropEntryDefinition.Item(100, "火龙魔衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(100, "火龙魔衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(100, "玄天宝衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(100, "玄天宝衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(100, "修罗血衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(100, "修罗血衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(6, "金戒指"));
            table.Drops.Add(DropEntryDefinition.Item(10, "珍珠戒指"));
            table.Drops.Add(DropEntryDefinition.Item(10, "黑色水晶戒指"));
            table.Drops.Add(DropEntryDefinition.Item(10, "蛇眼戒指"));
            table.Drops.Add(DropEntryDefinition.Item(12, "降妖除魔戒指"));
            table.Drops.Add(DropEntryDefinition.Item(12, "珊瑚戒指"));
            table.Drops.Add(DropEntryDefinition.Item(10, "魅力戒指"));
            table.Drops.Add(DropEntryDefinition.Item(10, "道德戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "龙之戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "红宝石戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "铂金戒指"));
            table.Drops.Add(DropEntryDefinition.Item(300, "鬼刃环"));
            table.Drops.Add(DropEntryDefinition.Item(300, "奥玛环"));
            table.Drops.Add(DropEntryDefinition.Item(300, "心意环"));
            table.Drops.Add(DropEntryDefinition.Item(800, "雷雳环"));
            table.Drops.Add(DropEntryDefinition.Item(800, "无极环"));
            table.Drops.Add(DropEntryDefinition.Item(800, "太极环"));
            table.Drops.Add(DropEntryDefinition.Item(700, "抗魔轮"));
            table.Drops.Add(DropEntryDefinition.Item(700, "伏魔轮"));
            table.Drops.Add(DropEntryDefinition.Item(700, "八极轮"));
            table.Drops.Add(DropEntryDefinition.Item(300, "三眼手镯"));
            table.Drops.Add(DropEntryDefinition.Item(300, "思贝尔手镯"));
            table.Drops.Add(DropEntryDefinition.Item(170, "幽灵手套"));
            table.Drops.Add(DropEntryDefinition.Item(14, "避邪项链"));
            table.Drops.Add(DropEntryDefinition.Item(130, "天珠项链"));
            table.Drops.Add(DropEntryDefinition.Item(130, "生命项链"));
            table.Drops.Add(DropEntryDefinition.Item(130, "幽灵项链"));
            table.Drops.Add(DropEntryDefinition.Item(20, "放大镜"));
            table.Drops.Add(DropEntryDefinition.Item(20, "竹笛"));
            table.Drops.Add(DropEntryDefinition.Item(20, "蓝翡翠项链"));
            table.Drops.Add(DropEntryDefinition.Item(18, "赤燐石(大)"));
            table.Drops.Add(DropEntryDefinition.Item(18, "木青石(大)"));
            table.Drops.Add(DropEntryDefinition.Item(18, "芷心石(大)"));
            table.Drops.Add(DropEntryDefinition.Item(40, "晴岚石(特)"));
            table.Drops.Add(DropEntryDefinition.Item(40, "青云石(特)"));
            table.Drops.Add(DropEntryDefinition.Item(40, "绿魔石(特)"));
            table.Drops.Add(DropEntryDefinition.Item(35, "避水珠"));
            table.Drops.Add(DropEntryDefinition.Item(120, "狮子吼"));
            table.Drops.Add(DropEntryDefinition.Item(120, "狂风斩"));
            table.Drops.Add(DropEntryDefinition.Item(120, "空破闪"));

            registry.Drops.Register(table);
        }
    }
}
