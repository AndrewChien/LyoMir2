using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/电元素.txt
    /// Key：Drops/电元素
    /// </summary>
    public sealed class Drops_电元素_4118ca09 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/电元素");

            table.Drops.Add(DropEntryDefinition.GoldDrop(30, 2500u));
            table.Drops.Add(DropEntryDefinition.Item(40, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(40, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(40, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(40, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(40, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(40, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(40, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(40, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(2500, "勇猛神珠"));
            table.Drops.Add(DropEntryDefinition.Item(2500, "仙界神珠"));
            table.Drops.Add(DropEntryDefinition.Item(2500, "魔性神珠"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "守护神珠"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "制魔神珠"));
            table.Drops.Add(DropEntryDefinition.Item(3500, "强化神珠"));
            table.Drops.Add(DropEntryDefinition.Item(3250, "中毒神珠"));
            table.Drops.Add(DropEntryDefinition.Item(3250, "酷寒神珠"));
            table.Drops.Add(DropEntryDefinition.Item(3300, "疾风神珠"));
            table.Drops.Add(DropEntryDefinition.Item(3300, "集中神珠"));
            table.Drops.Add(DropEntryDefinition.Item(3300, "回避神珠"));

            registry.Drops.Register(table);
        }
    }
}
