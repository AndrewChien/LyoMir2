using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑锤猫卫.txt
    /// Key：Drops/黑锤猫卫
    /// </summary>
    public sealed class Drops_黑锤猫卫_79504f13 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑锤猫卫");


            registry.Drops.Register(table);
        }
    }
}
