using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/火之气息.txt
    /// Key：Drops/火之气息
    /// </summary>
    public sealed class Drops_火之气息_9f911c1d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/火之气息");


            registry.Drops.Register(table);
        }
    }
}
