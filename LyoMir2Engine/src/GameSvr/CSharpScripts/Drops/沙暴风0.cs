using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/沙暴风0.txt
    /// Key：Drops/沙暴风0
    /// </summary>
    public sealed class Drops_沙暴风0_ad16cd33 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/沙暴风0");


            registry.Drops.Register(table);
        }
    }
}
