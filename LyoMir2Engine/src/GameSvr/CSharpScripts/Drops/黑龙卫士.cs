using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑龙卫士.txt
    /// Key：Drops/黑龙卫士
    /// </summary>
    public sealed class Drops_黑龙卫士_dad52acd : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑龙卫士");

            table.Drops.Add(DropEntryDefinition.GoldDrop(5, 500u));

            registry.Drops.Register(table);
        }
    }
}
