using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑沙0.txt
    /// Key：Drops/黑沙0
    /// </summary>
    public sealed class Drops_黑沙0_1fc3ec43 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑沙0");


            registry.Drops.Register(table);
        }
    }
}
