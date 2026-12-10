using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/冰封雪人0.txt
    /// Key：Drops/冰封雪人0
    /// </summary>
    public sealed class Drops_冰封雪人0_c0362045 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/冰封雪人0");


            registry.Drops.Register(table);
        }
    }
}
