using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/姜饼人0.txt
    /// Key：Drops/姜饼人0
    /// </summary>
    public sealed class Drops_姜饼人0_6bf072dc : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/姜饼人0");


            registry.Drops.Register(table);
        }
    }
}
