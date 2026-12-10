using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/舌刃大虫.txt
    /// Key：Drops/舌刃大虫
    /// </summary>
    public sealed class Drops_舌刃大虫_6724c1d4 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/舌刃大虫");

            table.Drops.Add(DropEntryDefinition.GoldDrop(1, 35000u));

            registry.Drops.Register(table);
        }
    }
}
