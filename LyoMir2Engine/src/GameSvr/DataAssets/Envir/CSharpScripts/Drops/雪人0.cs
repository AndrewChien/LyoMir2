using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/雪人0.txt
    /// Key：Drops/雪人0
    /// </summary>
    public sealed class Drops_雪人0_7f5ea3a8 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/雪人0");


            registry.Drops.Register(table);
        }
    }
}
