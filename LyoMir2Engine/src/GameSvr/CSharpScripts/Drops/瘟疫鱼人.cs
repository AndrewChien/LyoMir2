using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/瘟疫鱼人.txt
    /// Key：Drops/瘟疫鱼人
    /// </summary>
    public sealed class Drops_瘟疫鱼人_33d3759b : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/瘟疫鱼人");


            registry.Drops.Register(table);
        }
    }
}
