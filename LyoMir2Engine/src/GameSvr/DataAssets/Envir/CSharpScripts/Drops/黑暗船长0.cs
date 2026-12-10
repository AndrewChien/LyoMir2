using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑暗船长0.txt
    /// Key：Drops/黑暗船长0
    /// </summary>
    public sealed class Drops_黑暗船长0_d465ace4 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑暗船长0");


            registry.Drops.Register(table);
        }
    }
}
