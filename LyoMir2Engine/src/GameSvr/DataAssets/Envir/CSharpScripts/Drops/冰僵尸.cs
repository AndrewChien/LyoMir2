using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/冰僵尸.txt
    /// Key：Drops/冰僵尸
    /// </summary>
    public sealed class Drops_冰僵尸_cdade9e9 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/冰僵尸");

            table.Drops.Add(DropEntryDefinition.GoldDrop(15, 2500u));
            table.Drops.Add(DropEntryDefinition.Item(15, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(15, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(25, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(50, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(40, "大骨头"));
            table.Drops.Add(DropEntryDefinition.Item(100, "坚固的绳子"));

            registry.Drops.Register(table);
        }
    }
}
