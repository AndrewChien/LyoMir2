using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/碧蓝幼蛇0.txt
    /// Key：Drops/碧蓝幼蛇0
    /// </summary>
    public sealed class Drops_碧蓝幼蛇0_183e9d85 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/碧蓝幼蛇0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(1, 8500u));
            table.Drops.Add(DropEntryDefinition.Item(100, "炼狱"));
            table.Drops.Add(DropEntryDefinition.Item(100, "魔杖"));
            table.Drops.Add(DropEntryDefinition.Item(100, "银蛇"));
            table.Drops.Add(DropEntryDefinition.Item(100, "双极刀"));
            table.Drops.Add(DropEntryDefinition.Item(100, "紫晶项链"));
            table.Drops.Add(DropEntryDefinition.Item(100, "生命项链"));
            table.Drops.Add(DropEntryDefinition.Item(100, "天珠项链"));
            table.Drops.Add(DropEntryDefinition.Item(400, "绿色项链"));
            table.Drops.Add(DropEntryDefinition.Item(400, "恶魔铃铛"));
            table.Drops.Add(DropEntryDefinition.Item(400, "灵魂项链"));
            table.Drops.Add(DropEntryDefinition.Item(200, "龙之戒指"));
            table.Drops.Add(DropEntryDefinition.Item(200, "红宝石戒指"));
            table.Drops.Add(DropEntryDefinition.Item(200, "铂金戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "赤燐石(大)"));
            table.Drops.Add(DropEntryDefinition.Item(100, "木青石(大)"));
            table.Drops.Add(DropEntryDefinition.Item(100, "晴岚石(大)"));
            table.Drops.Add(DropEntryDefinition.Item(100, "青云石(大)"));
            table.Drops.Add(DropEntryDefinition.Item(100, "绿魔石(大)"));
            table.Drops.Add(DropEntryDefinition.Item(1, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(1, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(1, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(1, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(2, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(2, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(2, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(2, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(2, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(5, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(10, "万年雪霜"));

            registry.Drops.Register(table);
        }
    }
}
