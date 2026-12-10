using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/守卫.txt
    /// Key：Drops/守卫
    /// </summary>
    public sealed class Drops_守卫_52e8efad : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/守卫");


            registry.Drops.Register(table);
        }
    }
}
