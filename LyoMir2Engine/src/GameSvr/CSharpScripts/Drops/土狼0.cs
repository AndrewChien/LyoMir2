using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/土狼0.txt
    /// Key：Drops/土狼0
    /// </summary>
    public sealed class Drops_土狼0_b04a9e5a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/土狼0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 100u));

            registry.Drops.Register(table);
        }
    }
}
