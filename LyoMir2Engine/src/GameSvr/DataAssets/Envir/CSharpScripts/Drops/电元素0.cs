using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/电元素0.txt
    /// Key：Drops/电元素0
    /// </summary>
    public sealed class Drops_电元素0_ee35d1c3 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/电元素0");


            registry.Drops.Register(table);
        }
    }
}
