using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/阳龙王0.txt
    /// Key：Drops/阳龙王0
    /// </summary>
    public sealed class Drops_阳龙王0_4f53d56f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/阳龙王0");


            registry.Drops.Register(table);
        }
    }
}
