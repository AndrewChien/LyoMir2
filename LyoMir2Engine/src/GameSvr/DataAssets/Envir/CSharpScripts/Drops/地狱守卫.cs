using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/地狱守卫.txt
    /// Key：Drops/地狱守卫
    /// </summary>
    public sealed class Drops_地狱守卫_72175d36 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/地狱守卫");


            registry.Drops.Register(table);
        }
    }
}
