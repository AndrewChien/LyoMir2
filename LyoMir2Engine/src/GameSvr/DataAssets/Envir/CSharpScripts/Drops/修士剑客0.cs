using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/修士剑客0.txt
    /// Key：Drops/修士剑客0
    /// </summary>
    public sealed class Drops_修士剑客0_8bdc15ad : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/修士剑客0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 2000u));

            registry.Drops.Register(table);
        }
    }
}
