using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/冰墙3.txt
    /// Key：Drops/冰墙3
    /// </summary>
    public sealed class Drops_冰墙3_2f844495 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/冰墙3");


            registry.Drops.Register(table);
        }
    }
}
