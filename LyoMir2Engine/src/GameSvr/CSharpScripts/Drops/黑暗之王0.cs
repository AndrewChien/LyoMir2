using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑暗之王0.txt
    /// Key：Drops/黑暗之王0
    /// </summary>
    public sealed class Drops_黑暗之王0_c0dbe00a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑暗之王0");


            registry.Drops.Register(table);
        }
    }
}
