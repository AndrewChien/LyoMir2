using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/冰封学者0.txt
    /// Key：Drops/冰封学者0
    /// </summary>
    public sealed class Drops_冰封学者0_1a49cdc0 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/冰封学者0");


            registry.Drops.Register(table);
        }
    }
}
