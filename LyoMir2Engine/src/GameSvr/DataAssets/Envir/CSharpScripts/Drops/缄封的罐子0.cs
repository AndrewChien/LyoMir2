using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/缄封的罐子0.txt
    /// Key：Drops/缄封的罐子0
    /// </summary>
    public sealed class Drops_缄封的罐子0_d249919b : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/缄封的罐子0");


            registry.Drops.Register(table);
        }
    }
}
