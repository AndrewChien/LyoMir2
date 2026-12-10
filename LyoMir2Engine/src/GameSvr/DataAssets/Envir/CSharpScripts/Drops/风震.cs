using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/风震.txt
    /// Key：Drops/风震
    /// </summary>
    public sealed class Drops_风震_05e7ba88 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/风震");


            registry.Drops.Register(table);
        }
    }
}
