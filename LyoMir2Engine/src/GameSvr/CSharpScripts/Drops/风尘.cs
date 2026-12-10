using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/风尘.txt
    /// Key：Drops/风尘
    /// </summary>
    public sealed class Drops_风尘_9a29168e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/风尘");


            registry.Drops.Register(table);
        }
    }
}
