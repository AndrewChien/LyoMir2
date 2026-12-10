using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑猩猩.txt
    /// Key：Drops/黑猩猩
    /// </summary>
    public sealed class Drops_黑猩猩_711fcf87 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑猩猩");


            registry.Drops.Register(table);
        }
    }
}
