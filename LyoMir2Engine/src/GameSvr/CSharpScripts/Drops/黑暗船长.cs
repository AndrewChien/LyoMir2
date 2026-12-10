using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑暗船长.txt
    /// Key：Drops/黑暗船长
    /// </summary>
    public sealed class Drops_黑暗船长_d718de29 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑暗船长");


            registry.Drops.Register(table);
        }
    }
}
