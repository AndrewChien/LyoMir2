using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/雪太狼.txt
    /// Key：Drops/雪太狼
    /// </summary>
    public sealed class Drops_雪太狼_3db9c125 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/雪太狼");

            table.Drops.Add(DropEntryDefinition.GoldDrop(5, 20000u));
            table.Drops.Add(DropEntryDefinition.Item(120, "雪太狼的尖牙"));
            table.Drops.Add(DropEntryDefinition.Item(2, "祝融石碎片"));

            registry.Drops.Register(table);
        }
    }
}
