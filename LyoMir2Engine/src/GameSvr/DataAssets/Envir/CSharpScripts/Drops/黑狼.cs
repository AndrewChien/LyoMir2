using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑狼.txt
    /// Key：Drops/黑狼
    /// </summary>
    public sealed class Drops_黑狼_2e004a1a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑狼");


            registry.Drops.Register(table);
        }
    }
}
