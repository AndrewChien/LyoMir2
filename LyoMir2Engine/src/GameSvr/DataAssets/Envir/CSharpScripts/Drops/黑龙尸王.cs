using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑龙尸王.txt
    /// Key：Drops/黑龙尸王
    /// </summary>
    public sealed class Drops_黑龙尸王_3e5db65b : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑龙尸王");


            registry.Drops.Register(table);
        }
    }
}
