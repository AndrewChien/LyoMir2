using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/玛鲁.txt
    /// Key：Drops/玛鲁
    /// </summary>
    public sealed class Drops_玛鲁_528ec650 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/玛鲁");


            registry.Drops.Register(table);
        }
    }
}
