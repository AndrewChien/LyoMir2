using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑暗亡灵0.txt
    /// Key：Drops/黑暗亡灵0
    /// </summary>
    public sealed class Drops_黑暗亡灵0_94804792 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑暗亡灵0");


            registry.Drops.Register(table);
        }
    }
}
