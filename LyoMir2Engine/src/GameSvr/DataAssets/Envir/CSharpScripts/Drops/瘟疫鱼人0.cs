using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/瘟疫鱼人0.txt
    /// Key：Drops/瘟疫鱼人0
    /// </summary>
    public sealed class Drops_瘟疫鱼人0_7454e36a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/瘟疫鱼人0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(1, 2000u));

            registry.Drops.Register(table);
        }
    }
}
