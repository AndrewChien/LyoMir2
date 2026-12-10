using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/狼0.txt
    /// Key：Drops/狼0
    /// </summary>
    public sealed class Drops_狼0_f3b2c200 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/狼0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 100u));

            registry.Drops.Register(table);
        }
    }
}
