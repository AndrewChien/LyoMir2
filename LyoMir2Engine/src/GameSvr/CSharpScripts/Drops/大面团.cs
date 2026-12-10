using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/大面团.txt
    /// Key：Drops/大面团
    /// </summary>
    public sealed class Drops_大面团_ceec3b05 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/大面团");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 1000u));

            registry.Drops.Register(table);
        }
    }
}
