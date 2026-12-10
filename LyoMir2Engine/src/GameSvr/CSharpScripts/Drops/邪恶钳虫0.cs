using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/邪恶钳虫0.txt
    /// Key：Drops/邪恶钳虫0
    /// </summary>
    public sealed class Drops_邪恶钳虫0_90fb302a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/邪恶钳虫0");

            table.Drops.Add(DropEntryDefinition.Item(10, "龙之宝剑"));

            registry.Drops.Register(table);
        }
    }
}
