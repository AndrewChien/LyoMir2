using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/月魔蜘蛛.txt
    /// Key：Drops/月魔蜘蛛
    /// </summary>
    public sealed class Drops_月魔蜘蛛_f7d6eca2 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/月魔蜘蛛");

            table.Drops.Add(DropEntryDefinition.GoldDrop(5, 500u));
            table.Drops.Add(DropEntryDefinition.Item(1000000, "麻痹戒指"));
            table.Drops.Add(DropEntryDefinition.Item(10, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(40, "回城卷"));
            table.Drops.Add(DropEntryDefinition.Item(2, "蝙蝠毒", questRequired: true));

            registry.Drops.Register(table);
        }
    }
}
