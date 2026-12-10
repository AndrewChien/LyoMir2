using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代骷髅武士.txt
    /// Key：Drops/古代骷髅武士
    /// </summary>
    public sealed class Drops_古代骷髅武士_575ec5e8 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代骷髅武士");

            table.Drops.Add(DropEntryDefinition.GoldDrop(1, 50u));

            registry.Drops.Register(table);
        }
    }
}
