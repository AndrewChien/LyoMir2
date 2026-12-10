using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/风筝.txt
    /// Key：Drops/风筝
    /// </summary>
    public sealed class Drops_风筝_44fef639 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/风筝");


            registry.Drops.Register(table);
        }
    }
}
