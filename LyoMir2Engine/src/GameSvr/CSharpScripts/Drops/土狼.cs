using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/土狼.txt
    /// Key：Drops/土狼
    /// </summary>
    public sealed class Drops_土狼_10e9dc03 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/土狼");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 100u));

            registry.Drops.Register(table);
        }
    }
}
