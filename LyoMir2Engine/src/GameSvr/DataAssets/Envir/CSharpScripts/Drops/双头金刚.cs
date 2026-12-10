using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/双头金刚.txt
    /// Key：Drops/双头金刚
    /// </summary>
    public sealed class Drops_双头金刚_f21e3ea7 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/双头金刚");


            registry.Drops.Register(table);
        }
    }
}
