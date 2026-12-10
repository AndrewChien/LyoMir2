using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/山洞石像2.txt
    /// Key：Drops/山洞石像2
    /// </summary>
    public sealed class Drops_山洞石像2_0adfbed6 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/山洞石像2");


            registry.Drops.Register(table);
        }
    }
}
