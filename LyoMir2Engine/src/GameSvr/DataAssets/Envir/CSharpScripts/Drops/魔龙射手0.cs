using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/魔龙射手0.txt
    /// Key：Drops/魔龙射手0
    /// </summary>
    public sealed class Drops_魔龙射手0_17af9190 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/魔龙射手0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(5, 7000u));
            table.Drops.Add(DropEntryDefinition.Item(100, "修罗"));
            table.Drops.Add(DropEntryDefinition.Item(100, "鬼面甲胄(男)"));
            table.Drops.Add(DropEntryDefinition.Item(100, "鬼面甲胄(女)"));
            table.Drops.Add(DropEntryDefinition.Item(100, "火龙魔衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(100, "火龙魔衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(100, "玄天宝衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(100, "玄天宝衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(100, "修罗血衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(100, "修罗血衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(14, "避邪项链"));
            table.Drops.Add(DropEntryDefinition.Item(130, "天珠项链"));
            table.Drops.Add(DropEntryDefinition.Item(130, "生命项链"));
            table.Drops.Add(DropEntryDefinition.Item(130, "幽灵项链"));
            table.Drops.Add(DropEntryDefinition.Item(20, "放大镜"));
            table.Drops.Add(DropEntryDefinition.Item(20, "竹笛"));
            table.Drops.Add(DropEntryDefinition.Item(20, "蓝翡翠项链"));
            table.Drops.Add(DropEntryDefinition.Item(40, "紫晶项链"));
            table.Drops.Add(DropEntryDefinition.Item(600, "抗魔轮"));
            table.Drops.Add(DropEntryDefinition.Item(600, "伏魔轮"));
            table.Drops.Add(DropEntryDefinition.Item(600, "八极轮"));
            table.Drops.Add(DropEntryDefinition.Item(30, "辟邪手镯"));
            table.Drops.Add(DropEntryDefinition.Item(30, "金手镯"));
            table.Drops.Add(DropEntryDefinition.Item(12, "降妖除魔戒指"));
            table.Drops.Add(DropEntryDefinition.Item(12, "珊瑚戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "龙之戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "红宝石戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "铂金戒指"));
            table.Drops.Add(DropEntryDefinition.Item(400, "鬼刃环"));
            table.Drops.Add(DropEntryDefinition.Item(400, "奥玛环"));
            table.Drops.Add(DropEntryDefinition.Item(400, "心意环"));
            table.Drops.Add(DropEntryDefinition.Item(800, "雷雳环"));
            table.Drops.Add(DropEntryDefinition.Item(800, "无极环"));
            table.Drops.Add(DropEntryDefinition.Item(800, "太极环"));
            table.Drops.Add(DropEntryDefinition.Item(18, "赤燐石(大)"));
            table.Drops.Add(DropEntryDefinition.Item(18, "木青石(大)"));
            table.Drops.Add(DropEntryDefinition.Item(18, "芷心石(大)"));
            table.Drops.Add(DropEntryDefinition.Item(50, "晴岚石(特)"));
            table.Drops.Add(DropEntryDefinition.Item(50, "青云石(特)"));
            table.Drops.Add(DropEntryDefinition.Item(50, "绿魔石(特)"));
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
            table.Drops.Add(DropEntryDefinition.Item(35, "避魂珠"));
            table.Drops.Add(DropEntryDefinition.Item(35, "准确珠"));
            table.Drops.Add(DropEntryDefinition.Item(4, "龙鳞"));

            registry.Drops.Register(table);
        }
    }
}
