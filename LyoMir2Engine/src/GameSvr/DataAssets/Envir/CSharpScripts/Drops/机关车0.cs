using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/机关车0.txt
    /// Key：Drops/机关车0
    /// </summary>
    public sealed class Drops_机关车0_42d0ba26 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/机关车0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 2000u));

            registry.Drops.Register(table);
        }
    }
}
