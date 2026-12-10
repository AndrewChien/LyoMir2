using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/南蛮白虎0.txt
    /// Key：Drops/南蛮白虎0
    /// </summary>
    public sealed class Drops_南蛮白虎0_fcaaaaab : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/南蛮白虎0");


            registry.Drops.Register(table);
        }
    }
}
