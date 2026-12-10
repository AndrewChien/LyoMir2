using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黄金幼蛇.txt
    /// Key：Drops/黄金幼蛇
    /// </summary>
    public sealed class Drops_黄金幼蛇_2e144110 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黄金幼蛇");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 4500u));
            table.Drops.Add(DropEntryDefinition.Item(2000, "炼狱"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "魔杖"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "银蛇"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "双极刀"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "紫晶项链"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "生命项链"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "天珠项链"));
            table.Drops.Add(DropEntryDefinition.Item(5000, "绿色项链"));
            table.Drops.Add(DropEntryDefinition.Item(5000, "恶魔铃铛"));
            table.Drops.Add(DropEntryDefinition.Item(5000, "灵魂项链"));
            table.Drops.Add(DropEntryDefinition.Item(4000, "龙之戒指"));
            table.Drops.Add(DropEntryDefinition.Item(4000, "红宝石戒指"));
            table.Drops.Add(DropEntryDefinition.Item(4000, "铂金戒指"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "赤燐石(大)"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "木青石(大)"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "晴岚石(大)"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "青云石(大)"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "绿魔石(大)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(25, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(25, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(25, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(25, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(50, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(100, "万年雪霜"));

            registry.Drops.Register(table);
        }
    }
}
