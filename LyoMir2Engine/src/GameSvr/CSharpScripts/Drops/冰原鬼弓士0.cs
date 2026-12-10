using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/冰原鬼弓士0.txt
    /// Key：Drops/冰原鬼弓士0
    /// </summary>
    public sealed class Drops_冰原鬼弓士0_0c67de92 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/冰原鬼弓士0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(5, 2000u));
            table.Drops.Add(DropEntryDefinition.Item(2, "祝融石碎片"));

            registry.Drops.Register(table);
        }
    }
}
