using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/楔蛾.txt
    /// Key：Drops/楔蛾
    /// </summary>
    public sealed class Drops_楔蛾_ee4d04c7 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/楔蛾");

            table.Drops.Add(DropEntryDefinition.Item(1800, "赤燐石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(1800, "木青石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(1800, "芷心石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(1800, "晴岚石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(1800, "青云石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(1800, "绿魔石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(3800, "赤燐石(小)"));
            table.Drops.Add(DropEntryDefinition.Item(3800, "木青石(小)"));
            table.Drops.Add(DropEntryDefinition.Item(3800, "芷心石(小)"));
            table.Drops.Add(DropEntryDefinition.Item(3800, "晴岚石(小)"));
            table.Drops.Add(DropEntryDefinition.Item(3800, "青云石(小)"));
            table.Drops.Add(DropEntryDefinition.Item(3800, "绿魔石(小)"));
            table.Drops.Add(DropEntryDefinition.Item(5, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(5, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "太阳水"));

            registry.Drops.Register(table);
        }
    }
}
