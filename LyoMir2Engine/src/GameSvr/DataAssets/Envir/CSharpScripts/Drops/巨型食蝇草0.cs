using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/巨型食蝇草0.txt
    /// Key：Drops/巨型食蝇草0
    /// </summary>
    public sealed class Drops_巨型食蝇草0_e8e55de1 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/巨型食蝇草0");


            registry.Drops.Register(table);
        }
    }
}
