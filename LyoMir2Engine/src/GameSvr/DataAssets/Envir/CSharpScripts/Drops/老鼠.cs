using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/老鼠.txt
    /// Key：Drops/老鼠
    /// </summary>
    public sealed class Drops_老鼠_c5aaa84e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/老鼠");


            registry.Drops.Register(table);
        }
    }
}
