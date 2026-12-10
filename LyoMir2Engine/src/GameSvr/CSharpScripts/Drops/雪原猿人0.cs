using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/雪原猿人0.txt
    /// Key：Drops/雪原猿人0
    /// </summary>
    public sealed class Drops_雪原猿人0_026fb05a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/雪原猿人0");


            registry.Drops.Register(table);
        }
    }
}
