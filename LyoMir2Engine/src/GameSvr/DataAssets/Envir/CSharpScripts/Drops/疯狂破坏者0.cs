using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/疯狂破坏者0.txt
    /// Key：Drops/疯狂破坏者0
    /// </summary>
    public sealed class Drops_疯狂破坏者0_dfb26505 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/疯狂破坏者0");


            registry.Drops.Register(table);
        }
    }
}
