using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/雪太狼0.txt
    /// Key：Drops/雪太狼0
    /// </summary>
    public sealed class Drops_雪太狼0_94baef5a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/雪太狼0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(5, 20000u));
            table.Drops.Add(DropEntryDefinition.Item(2, "祝融石碎片"));
            table.Drops.Add(DropEntryDefinition.Item(80, "雪太狼的尖牙"));

            registry.Drops.Register(table);
        }
    }
}
