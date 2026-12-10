using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/月灵.txt
    /// Key：Drops/月灵
    /// </summary>
    public sealed class Drops_月灵_bb324cea : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/月灵");

            table.Drops.Add(DropEntryDefinition.GoldDrop(1, 50u));

            registry.Drops.Register(table);
        }
    }
}
