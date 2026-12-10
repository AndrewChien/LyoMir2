using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/弦月坛术士1.txt
    /// Key：Drops/弦月坛术士1
    /// </summary>
    public sealed class Drops_弦月坛术士1_56c035bf : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/弦月坛术士1");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 100u));

            registry.Drops.Register(table);
        }
    }
}
