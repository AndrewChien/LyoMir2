using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/变异巨藤.txt
    /// Key：Drops/变异巨藤
    /// </summary>
    public sealed class Drops_变异巨藤_7e542ef3 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/变异巨藤");


            registry.Drops.Register(table);
        }
    }
}
