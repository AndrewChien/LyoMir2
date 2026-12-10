using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/巡城侍卫.txt
    /// Key：Drops/巡城侍卫
    /// </summary>
    public sealed class Drops_巡城侍卫_b589aa10 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/巡城侍卫");


            registry.Drops.Register(table);
        }
    }
}
