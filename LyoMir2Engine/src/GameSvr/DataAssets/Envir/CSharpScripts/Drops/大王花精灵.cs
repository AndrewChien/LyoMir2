using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/大王花精灵.txt
    /// Key：Drops/大王花精灵
    /// </summary>
    public sealed class Drops_大王花精灵_4f6e2a58 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/大王花精灵");


            registry.Drops.Register(table);
        }
    }
}
