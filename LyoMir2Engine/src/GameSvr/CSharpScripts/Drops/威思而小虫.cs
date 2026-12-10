using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/威思而小虫.txt
    /// Key：Drops/威思而小虫
    /// </summary>
    public sealed class Drops_威思而小虫_539c27ea : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/威思而小虫");


            registry.Drops.Register(table);
        }
    }
}
