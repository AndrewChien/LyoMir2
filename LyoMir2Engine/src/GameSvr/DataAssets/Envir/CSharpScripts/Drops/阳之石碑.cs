using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/阳之石碑.txt
    /// Key：Drops/阳之石碑
    /// </summary>
    public sealed class Drops_阳之石碑_0405ba73 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/阳之石碑");

            table.Drops.Add(DropEntryDefinition.GoldDrop(5, 1000u));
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
            table.Drops.Add(DropEntryDefinition.Item(5000, "火灵神刀"));
            table.Drops.Add(DropEntryDefinition.Item(5000, "雷镰枪"));
            table.Drops.Add(DropEntryDefinition.Item(5000, "石竹扇"));
            table.Drops.Add(DropEntryDefinition.Item(5000, "冷月刀"));
            table.Drops.Add(DropEntryDefinition.Item(700, "战神盔甲(男)"));
            table.Drops.Add(DropEntryDefinition.Item(700, "战神盔甲(女)"));
            table.Drops.Add(DropEntryDefinition.Item(700, "恶魔长袍(男)"));
            table.Drops.Add(DropEntryDefinition.Item(700, "恶魔长袍(女)"));
            table.Drops.Add(DropEntryDefinition.Item(700, "幽灵战衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(700, "幽灵战衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(700, "炎红衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(700, "炎红衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "鬼面甲胄(男)"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "赤鳞靴"));
            table.Drops.Add(DropEntryDefinition.Item(60, "金戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "珍珠戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "黑色水晶戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "蛇眼戒指"));
            table.Drops.Add(DropEntryDefinition.Item(500, "降妖除魔戒指"));
            table.Drops.Add(DropEntryDefinition.Item(400, "珊瑚戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "魅力戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "道德戒指"));
            table.Drops.Add(DropEntryDefinition.Item(140, "避邪项链"));
            table.Drops.Add(DropEntryDefinition.Item(100, "放大镜"));
            table.Drops.Add(DropEntryDefinition.Item(100, "竹笛"));
            table.Drops.Add(DropEntryDefinition.Item(100, "蓝翡翠项链"));
            table.Drops.Add(DropEntryDefinition.Item(600, "晴岚石(大)"));
            table.Drops.Add(DropEntryDefinition.Item(600, "赤燐石(大)"));
            table.Drops.Add(DropEntryDefinition.Item(600, "绿魔石(大)"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "晴岚石(特)"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "赤燐石(特)"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "绿魔石(特)"));

            registry.Drops.Register(table);
        }
    }
}
