using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑蠼螋.txt
    /// Key：Drops/黑蠼螋
    /// </summary>
    public sealed class Drops_黑蠼螋_a395d857 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑蠼螋");


            registry.Drops.Register(table);
        }
    }
}
