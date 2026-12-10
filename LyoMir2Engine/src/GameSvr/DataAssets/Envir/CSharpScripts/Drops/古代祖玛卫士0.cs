using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代祖玛卫士0.txt
    /// Key：Drops/古代祖玛卫士0
    /// </summary>
    public sealed class Drops_古代祖玛卫士0_5f323920 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代祖玛卫士0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(5, 500u));

            registry.Drops.Register(table);
        }
    }
}
