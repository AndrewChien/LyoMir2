using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/火僵尸.txt
    /// Key：Drops/火僵尸
    /// </summary>
    public sealed class Drops_火僵尸_6df55e81 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/火僵尸");

            table.Drops.Add(DropEntryDefinition.GoldDrop(15, 2500u));
            table.Drops.Add(DropEntryDefinition.Item(15, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(15, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(25, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(50, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(100, "坚固的绳子"));
            table.Drops.Add(DropEntryDefinition.Item(40, "大骨头"));

            registry.Drops.Register(table);
        }
    }
}
