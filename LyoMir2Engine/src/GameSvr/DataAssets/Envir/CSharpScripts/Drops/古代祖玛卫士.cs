using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代祖玛卫士.txt
    /// Key：Drops/古代祖玛卫士
    /// </summary>
    public sealed class Drops_古代祖玛卫士_410321f8 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代祖玛卫士");

            table.Drops.Add(DropEntryDefinition.GoldDrop(5, 500u));

            registry.Drops.Register(table);
        }
    }
}
