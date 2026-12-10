using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/冰墙1.txt
    /// Key：Drops/冰墙1
    /// </summary>
    public sealed class Drops_冰墙1_a6cfeca0 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/冰墙1");


            registry.Drops.Register(table);
        }
    }
}
