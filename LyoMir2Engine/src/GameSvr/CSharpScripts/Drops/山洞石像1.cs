using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/山洞石像1.txt
    /// Key：Drops/山洞石像1
    /// </summary>
    public sealed class Drops_山洞石像1_b85597ed : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/山洞石像1");


            registry.Drops.Register(table);
        }
    }
}
