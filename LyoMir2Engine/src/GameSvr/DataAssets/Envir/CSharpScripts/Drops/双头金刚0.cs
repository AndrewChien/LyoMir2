using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/双头金刚0.txt
    /// Key：Drops/双头金刚0
    /// </summary>
    public sealed class Drops_双头金刚0_6e9556c2 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/双头金刚0");


            registry.Drops.Register(table);
        }
    }
}
