using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/阴之石碑.txt
    /// Key：Drops/阴之石碑
    /// </summary>
    public sealed class Drops_阴之石碑_0f0e981e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/阴之石碑");

            table.Drops.Add(DropEntryDefinition.GoldDrop(5, 1000u));
            table.Drops.Add(DropEntryDefinition.Item(10, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "体力恢复药(特)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "魔力恢复药(特)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(20, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(100, "道力药水"));
            table.Drops.Add(DropEntryDefinition.Item(100, "破坏药水"));
            table.Drops.Add(DropEntryDefinition.Item(100, "魔法药水"));
            table.Drops.Add(DropEntryDefinition.Item(100, "疾风药水"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "火灵神刀"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "雷镰枪"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "石竹扇"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "冷月刀"));
            table.Drops.Add(DropEntryDefinition.Item(700, "战神盔甲(男)"));
            table.Drops.Add(DropEntryDefinition.Item(700, "战神盔甲(女)"));
            table.Drops.Add(DropEntryDefinition.Item(700, "恶魔长袍(男)"));
            table.Drops.Add(DropEntryDefinition.Item(700, "恶魔长袍(女)"));
            table.Drops.Add(DropEntryDefinition.Item(700, "幽灵战衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(700, "幽灵战衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(700, "炎红衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(700, "炎红衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "金刚腰带"));
            table.Drops.Add(DropEntryDefinition.Item(700, "辟邪手镯"));
            table.Drops.Add(DropEntryDefinition.Item(300, "金手镯"));
            table.Drops.Add(DropEntryDefinition.Item(140, "竹笛"));
            table.Drops.Add(DropEntryDefinition.Item(140, "放大镜"));
            table.Drops.Add(DropEntryDefinition.Item(140, "蓝翡翠项链"));
            table.Drops.Add(DropEntryDefinition.Item(500, "幽灵项链"));
            table.Drops.Add(DropEntryDefinition.Item(500, "天珠项链"));
            table.Drops.Add(DropEntryDefinition.Item(500, "生命项链"));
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
