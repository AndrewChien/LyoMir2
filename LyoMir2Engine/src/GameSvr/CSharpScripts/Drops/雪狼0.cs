using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/雪狼0.txt
    /// Key：Drops/雪狼0
    /// </summary>
    public sealed class Drops_雪狼0_24015a95 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/雪狼0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(5, 2000u));
            table.Drops.Add(DropEntryDefinition.Item(2, "祝融石碎片"));

            registry.Drops.Register(table);
        }
    }
}
