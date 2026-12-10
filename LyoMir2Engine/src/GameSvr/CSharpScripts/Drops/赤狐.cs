using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/赤狐.txt
    /// Key：Drops/赤狐
    /// </summary>
    public sealed class Drops_赤狐_e7b43991 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/赤狐");

            table.Drops.Add(DropEntryDefinition.GoldDrop(15, 2000u));
            table.Drops.Add(DropEntryDefinition.Item(300, "炼狱"));
            table.Drops.Add(DropEntryDefinition.Item(300, "银蛇"));
            table.Drops.Add(DropEntryDefinition.Item(300, "魔杖"));
            table.Drops.Add(DropEntryDefinition.Item(300, "双极刀"));
            table.Drops.Add(DropEntryDefinition.Item(880, "裁决之杖"));
            table.Drops.Add(DropEntryDefinition.Item(880, "骨玉权杖"));
            table.Drops.Add(DropEntryDefinition.Item(880, "无极棍"));
            table.Drops.Add(DropEntryDefinition.Item(880, "暗黑刀"));
            table.Drops.Add(DropEntryDefinition.Item(3200, "红狐项链"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "金刚铃项链"));
            table.Drops.Add(DropEntryDefinition.Item(780, "灵玉项链"));
            table.Drops.Add(DropEntryDefinition.Item(780, "幻魔石项链"));
            table.Drops.Add(DropEntryDefinition.Item(5800, "赤月神瑛"));
            table.Drops.Add(DropEntryDefinition.Item(3200, "红狐套袖"));
            table.Drops.Add(DropEntryDefinition.Item(5800, "紫缎套袖"));
            table.Drops.Add(DropEntryDefinition.Item(3200, "红狐戒指"));
            table.Drops.Add(DropEntryDefinition.Item(5800, "红花苓环"));
            table.Drops.Add(DropEntryDefinition.Item(10, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(20, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(20, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(20, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(100, "魔法药水"));
            table.Drops.Add(DropEntryDefinition.Item(100, "狐月神珠"));
            table.Drops.Add(DropEntryDefinition.Item(420, "钢铁腰带"));
            table.Drops.Add(DropEntryDefinition.Item(440, "赤鳞靴"));
            table.Drops.Add(DropEntryDefinition.Item(200, "灭天火"));
            table.Drops.Add(DropEntryDefinition.Item(200, "分身术"));

            registry.Drops.Register(table);
        }
    }
}
