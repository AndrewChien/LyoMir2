using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/沃玛教主10.txt
    /// Key：Drops/沃玛教主10
    /// </summary>
    public sealed class Drops_沃玛教主10_77cb2ee0 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/沃玛教主10");

            table.Drops.Add(DropEntryDefinition.GoldDrop(1, 15000u));

            registry.Drops.Register(table);
        }
    }
}
