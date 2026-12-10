using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/骷髅武士0.txt
    /// Key：Drops/骷髅武士0
    /// </summary>
    public sealed class Drops_骷髅武士0_adc36a7d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/骷髅武士0");


            registry.Drops.Register(table);
        }
    }
}
