using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/大角羊2.txt
    /// Key：Drops/大角羊2
    /// </summary>
    public sealed class Drops_大角羊2_7919b651 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/大角羊2");


            registry.Drops.Register(table);
        }
    }
}
