using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/独眼鼠.txt
    /// Key：Drops/独眼鼠
    /// </summary>
    public sealed class Drops_独眼鼠_5dc5bd56 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/独眼鼠");


            registry.Drops.Register(table);
        }
    }
}
