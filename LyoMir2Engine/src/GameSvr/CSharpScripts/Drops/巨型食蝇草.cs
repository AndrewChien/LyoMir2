using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/巨型食蝇草.txt
    /// Key：Drops/巨型食蝇草
    /// </summary>
    public sealed class Drops_巨型食蝇草_6b2624b8 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/巨型食蝇草");


            registry.Drops.Register(table);
        }
    }
}
