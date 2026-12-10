using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/石巨人.txt
    /// Key：Drops/石巨人
    /// </summary>
    public sealed class Drops_石巨人_a5081010 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/石巨人");


            registry.Drops.Register(table);
        }
    }
}
