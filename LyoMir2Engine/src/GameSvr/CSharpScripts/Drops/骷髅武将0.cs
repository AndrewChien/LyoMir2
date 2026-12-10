using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/骷髅武将0.txt
    /// Key：Drops/骷髅武将0
    /// </summary>
    public sealed class Drops_骷髅武将0_cccd8df2 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/骷髅武将0");


            registry.Drops.Register(table);
        }
    }
}
