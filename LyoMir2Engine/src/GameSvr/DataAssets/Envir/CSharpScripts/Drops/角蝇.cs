using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/角蝇.txt
    /// Key：Drops/角蝇
    /// </summary>
    public sealed class Drops_角蝇_23ee7ac9 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/角蝇");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 300u));
            table.Drops.Add(DropEntryDefinition.Item(10, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(40, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(2, "虫眼"));

            registry.Drops.Register(table);
        }
    }
}
