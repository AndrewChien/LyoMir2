using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/魔龙刀兵.txt
    /// Key：Drops/魔龙刀兵
    /// </summary>
    public sealed class Drops_魔龙刀兵_800efc34 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/魔龙刀兵");

            table.Drops.Add(DropEntryDefinition.GoldDrop(5, 500u));
            table.Drops.Add(DropEntryDefinition.Item(10, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "体力恢复药(特)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "魔力恢复药(特)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(20, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(100, "道力药水"));
            table.Drops.Add(DropEntryDefinition.Item(100, "破坏药水"));
            table.Drops.Add(DropEntryDefinition.Item(100, "魔法药水"));
            table.Drops.Add(DropEntryDefinition.Item(100, "疾风药水"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "鬼面甲胄(男)"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "鬼面甲胄(女)"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "火龙魔衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "火龙魔衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "玄天宝衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "玄天宝衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "修罗血衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "修罗血衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(60, "金戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "珍珠戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "黑色水晶戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "蛇眼戒指"));
            table.Drops.Add(DropEntryDefinition.Item(120, "降妖除魔戒指"));
            table.Drops.Add(DropEntryDefinition.Item(120, "珊瑚戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "魅力戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "道德戒指"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "龙之戒指"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "红宝石戒指"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "铂金戒指"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "鬼刃环"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "奥玛环"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "心意环"));
            table.Drops.Add(DropEntryDefinition.Item(4000, "雷雳环"));
            table.Drops.Add(DropEntryDefinition.Item(4000, "无极环"));
            table.Drops.Add(DropEntryDefinition.Item(4000, "太极环"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "抗魔轮"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "伏魔轮"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "八极轮"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "三眼手镯"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "思贝尔手镯"));
            table.Drops.Add(DropEntryDefinition.Item(700, "幽灵手套"));
            table.Drops.Add(DropEntryDefinition.Item(140, "避邪项链"));
            table.Drops.Add(DropEntryDefinition.Item(1300, "天珠项链"));
            table.Drops.Add(DropEntryDefinition.Item(1300, "生命项链"));
            table.Drops.Add(DropEntryDefinition.Item(1300, "幽灵项链"));
            table.Drops.Add(DropEntryDefinition.Item(200, "放大镜"));
            table.Drops.Add(DropEntryDefinition.Item(200, "竹笛"));
            table.Drops.Add(DropEntryDefinition.Item(200, "蓝翡翠项链"));
            table.Drops.Add(DropEntryDefinition.Item(200, "赤燐石(大)"));
            table.Drops.Add(DropEntryDefinition.Item(200, "木青石(大)"));
            table.Drops.Add(DropEntryDefinition.Item(200, "芷心石(大)"));
            table.Drops.Add(DropEntryDefinition.Item(550, "晴岚石(特)"));
            table.Drops.Add(DropEntryDefinition.Item(550, "青云石(特)"));
            table.Drops.Add(DropEntryDefinition.Item(550, "绿魔石(特)"));
            table.Drops.Add(DropEntryDefinition.Item(350, "避水珠"));
            table.Drops.Add(DropEntryDefinition.Item(400, "狮子吼"));
            table.Drops.Add(DropEntryDefinition.Item(400, "狂风斩"));
            table.Drops.Add(DropEntryDefinition.Item(400, "空破闪"));

            registry.Drops.Register(table);
        }
    }
}
