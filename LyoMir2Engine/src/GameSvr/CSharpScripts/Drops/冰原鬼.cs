using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/冰原鬼.txt
    /// Key：Drops/冰原鬼
    /// </summary>
    public sealed class Drops_冰原鬼_5c2166fe : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/冰原鬼");

            table.Drops.Add(DropEntryDefinition.GoldDrop(5, 2000u));
            table.Drops.Add(DropEntryDefinition.Item(2, "祝融石碎片"));

            registry.Drops.Register(table);
        }
    }
}
