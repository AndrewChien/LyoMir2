using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/抱脸虫.txt
    /// Key：Drops/抱脸虫
    /// </summary>
    public sealed class Drops_抱脸虫_18b044ed : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/抱脸虫");


            registry.Drops.Register(table);
        }
    }
}
