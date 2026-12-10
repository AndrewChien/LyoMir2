using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/冰封雪人.txt
    /// Key：Drops/冰封雪人
    /// </summary>
    public sealed class Drops_冰封雪人_51867c0d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/冰封雪人");


            registry.Drops.Register(table);
        }
    }
}
