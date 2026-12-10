using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/雪狼.txt
    /// Key：Drops/雪狼
    /// </summary>
    public sealed class Drops_雪狼_065359b4 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/雪狼");

            table.Drops.Add(DropEntryDefinition.GoldDrop(5, 2000u));
            table.Drops.Add(DropEntryDefinition.Item(2, "祝融石碎片"));

            registry.Drops.Register(table);
        }
    }
}
