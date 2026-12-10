using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑暗冤鬼.txt
    /// Key：Drops/黑暗冤鬼
    /// </summary>
    public sealed class Drops_黑暗冤鬼_2c0eecfd : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑暗冤鬼");


            registry.Drops.Register(table);
        }
    }
}
