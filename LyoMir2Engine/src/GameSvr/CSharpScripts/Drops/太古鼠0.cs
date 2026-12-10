using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/太古鼠0.txt
    /// Key：Drops/太古鼠0
    /// </summary>
    public sealed class Drops_太古鼠0_28d0ceea : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/太古鼠0");


            registry.Drops.Register(table);
        }
    }
}
