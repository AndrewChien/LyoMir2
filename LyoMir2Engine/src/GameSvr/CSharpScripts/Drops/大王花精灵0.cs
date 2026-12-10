using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/大王花精灵0.txt
    /// Key：Drops/大王花精灵0
    /// </summary>
    public sealed class Drops_大王花精灵0_1801c50b : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/大王花精灵0");


            registry.Drops.Register(table);
        }
    }
}
