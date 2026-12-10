using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/祖玛教主0.txt
    /// Key：Drops/祖玛教主0
    /// </summary>
    public sealed class Drops_祖玛教主0_c631569c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/祖玛教主0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(1, 15000u));

            registry.Drops.Register(table);
        }
    }
}
