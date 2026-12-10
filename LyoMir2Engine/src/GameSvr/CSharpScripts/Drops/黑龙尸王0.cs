using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑龙尸王0.txt
    /// Key：Drops/黑龙尸王0
    /// </summary>
    public sealed class Drops_黑龙尸王0_d2ff0e1b : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑龙尸王0");


            registry.Drops.Register(table);
        }
    }
}
