using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/沃玛护卫.txt
    /// Key：Drops/沃玛护卫
    /// </summary>
    public sealed class Drops_沃玛护卫_2d3fdf5d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/沃玛护卫");


            registry.Drops.Register(table);
        }
    }
}
