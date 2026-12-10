using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/秦庙石狮.txt
    /// Key：Drops/秦庙石狮
    /// </summary>
    public sealed class Drops_秦庙石狮_09eb0282 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/秦庙石狮");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 2000u));

            registry.Drops.Register(table);
        }
    }
}
