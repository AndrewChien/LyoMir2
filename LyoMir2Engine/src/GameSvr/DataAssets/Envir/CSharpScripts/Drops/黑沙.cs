using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑沙.txt
    /// Key：Drops/黑沙
    /// </summary>
    public sealed class Drops_黑沙_4a2f7b95 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑沙");


            registry.Drops.Register(table);
        }
    }
}
