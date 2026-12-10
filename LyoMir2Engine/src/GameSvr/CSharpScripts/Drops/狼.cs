using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/狼.txt
    /// Key：Drops/狼
    /// </summary>
    public sealed class Drops_狼_ad287694 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/狼");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 100u));
            table.Drops.Add(DropEntryDefinition.Item(5, "肉"));
            table.Drops.Add(DropEntryDefinition.Item(10, "肉"));

            registry.Drops.Register(table);
        }
    }
}
