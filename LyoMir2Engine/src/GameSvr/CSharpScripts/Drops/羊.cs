using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/羊.txt
    /// Key：Drops/羊
    /// </summary>
    public sealed class Drops_羊_37e7d64d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/羊");

            table.Drops.Add(DropEntryDefinition.Item(5, "羊肉"));
            table.Drops.Add(DropEntryDefinition.Item(10, "羊肉"));

            registry.Drops.Register(table);
        }
    }
}
