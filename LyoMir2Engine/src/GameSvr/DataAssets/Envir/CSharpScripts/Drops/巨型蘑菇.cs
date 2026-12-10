using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/巨型蘑菇.txt
    /// Key：Drops/巨型蘑菇
    /// </summary>
    public sealed class Drops_巨型蘑菇_28dcf370 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/巨型蘑菇");

            table.Drops.Add(DropEntryDefinition.Item(2, "蘑菇"));
            table.Drops.Add(DropEntryDefinition.Item(4, "蘑菇"));

            registry.Drops.Register(table);
        }
    }
}
