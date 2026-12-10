using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/恶魔之狼.txt
    /// Key：Drops/恶魔之狼
    /// </summary>
    public sealed class Drops_恶魔之狼_b7a9f3cf : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/恶魔之狼");

            table.Drops.Add(DropEntryDefinition.GoldDrop(15, 2500u));
            table.Drops.Add(DropEntryDefinition.Item(15, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(15, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(25, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(50, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(30, "恶魔之狼皮"));

            registry.Drops.Register(table);
        }
    }
}
