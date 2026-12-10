using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑龙雕像.txt
    /// Key：Drops/黑龙雕像
    /// </summary>
    public sealed class Drops_黑龙雕像_2a8ac3bc : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑龙雕像");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 10000u));

            registry.Drops.Register(table);
        }
    }
}
