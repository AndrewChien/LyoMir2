using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代骷髅0.txt
    /// Key：Drops/古代骷髅0
    /// </summary>
    public sealed class Drops_古代骷髅0_74ea7d87 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代骷髅0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 100u));

            registry.Drops.Register(table);
        }
    }
}
