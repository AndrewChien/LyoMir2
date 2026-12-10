using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/冰墙4.txt
    /// Key：Drops/冰墙4
    /// </summary>
    public sealed class Drops_冰墙4_77163275 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/冰墙4");


            registry.Drops.Register(table);
        }
    }
}
