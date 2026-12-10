using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/圣诞树0.txt
    /// Key：Drops/圣诞树0
    /// </summary>
    public sealed class Drops_圣诞树0_06f14091 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/圣诞树0");


            registry.Drops.Register(table);
        }
    }
}
