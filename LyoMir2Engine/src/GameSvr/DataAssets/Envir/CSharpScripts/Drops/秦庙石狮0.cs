using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/秦庙石狮0.txt
    /// Key：Drops/秦庙石狮0
    /// </summary>
    public sealed class Drops_秦庙石狮0_9bfaebcf : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/秦庙石狮0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 2000u));

            registry.Drops.Register(table);
        }
    }
}
