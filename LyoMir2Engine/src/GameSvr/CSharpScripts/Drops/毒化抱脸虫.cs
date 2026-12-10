using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/毒化抱脸虫.txt
    /// Key：Drops/毒化抱脸虫
    /// </summary>
    public sealed class Drops_毒化抱脸虫_ee8e2dea : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/毒化抱脸虫");


            registry.Drops.Register(table);
        }
    }
}
