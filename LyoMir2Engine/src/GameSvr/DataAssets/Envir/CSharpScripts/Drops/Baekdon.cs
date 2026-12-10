using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/Baekdon.txt
    /// Key：Drops/Baekdon
    /// </summary>
    public sealed class Drops_Baekdon_e3fa72bd : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/Baekdon");


            registry.Drops.Register(table);
        }
    }
}
