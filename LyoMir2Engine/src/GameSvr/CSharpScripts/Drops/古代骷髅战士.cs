using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代骷髅战士.txt
    /// Key：Drops/古代骷髅战士
    /// </summary>
    public sealed class Drops_古代骷髅战士_5809a179 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代骷髅战士");

            table.Drops.Add(DropEntryDefinition.GoldDrop(1, 2000u));

            registry.Drops.Register(table);
        }
    }
}
