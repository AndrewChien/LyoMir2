using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑狼0.txt
    /// Key：Drops/黑狼0
    /// </summary>
    public sealed class Drops_黑狼0_616264bd : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑狼0");


            registry.Drops.Register(table);
        }
    }
}
