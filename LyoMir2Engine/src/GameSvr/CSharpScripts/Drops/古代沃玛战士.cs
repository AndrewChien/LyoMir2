using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代沃玛战士.txt
    /// Key：Drops/古代沃玛战士
    /// </summary>
    public sealed class Drops_古代沃玛战士_f7e44bee : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代沃玛战士");

            table.Drops.Add(DropEntryDefinition.GoldDrop(3, 4000u));

            registry.Drops.Register(table);
        }
    }
}
