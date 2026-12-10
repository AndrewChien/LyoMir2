using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代掷斧骷髅.txt
    /// Key：Drops/古代掷斧骷髅
    /// </summary>
    public sealed class Drops_古代掷斧骷髅_4005ad42 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代掷斧骷髅");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 100u));

            registry.Drops.Register(table);
        }
    }
}
