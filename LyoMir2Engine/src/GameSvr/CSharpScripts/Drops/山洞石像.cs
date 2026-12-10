using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/山洞石像.txt
    /// Key：Drops/山洞石像
    /// </summary>
    public sealed class Drops_山洞石像_635aa261 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/山洞石像");


            registry.Drops.Register(table);
        }
    }
}
