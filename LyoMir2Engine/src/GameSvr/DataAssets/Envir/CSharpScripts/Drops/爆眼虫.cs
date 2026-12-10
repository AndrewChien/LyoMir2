using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/爆眼虫.txt
    /// Key：Drops/爆眼虫
    /// </summary>
    public sealed class Drops_爆眼虫_22fd74b6 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/爆眼虫");


            registry.Drops.Register(table);
        }
    }
}
