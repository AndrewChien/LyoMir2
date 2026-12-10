using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/大角羊1.txt
    /// Key：Drops/大角羊1
    /// </summary>
    public sealed class Drops_大角羊1_51df659d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/大角羊1");


            registry.Drops.Register(table);
        }
    }
}
