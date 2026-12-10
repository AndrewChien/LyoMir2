using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/毒蛾0.txt
    /// Key：Drops/毒蛾0
    /// </summary>
    public sealed class Drops_毒蛾0_213f2fda : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/毒蛾0");


            registry.Drops.Register(table);
        }
    }
}
