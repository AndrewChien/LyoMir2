using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/StoningSpider.txt
    /// Key：Drops/StoningSpider
    /// </summary>
    public sealed class Drops_StoningSpider_600d515c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/StoningSpider");


            registry.Drops.Register(table);
        }
    }
}
