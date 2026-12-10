using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/冰墙2.txt
    /// Key：Drops/冰墙2
    /// </summary>
    public sealed class Drops_冰墙2_5a0a9ab8 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/冰墙2");


            registry.Drops.Register(table);
        }
    }
}
