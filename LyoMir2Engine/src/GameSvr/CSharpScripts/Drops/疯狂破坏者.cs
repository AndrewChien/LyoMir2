using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/疯狂破坏者.txt
    /// Key：Drops/疯狂破坏者
    /// </summary>
    public sealed class Drops_疯狂破坏者_be2a150f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/疯狂破坏者");


            registry.Drops.Register(table);
        }
    }
}
