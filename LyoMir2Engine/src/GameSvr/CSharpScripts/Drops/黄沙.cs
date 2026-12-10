using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黄沙.txt
    /// Key：Drops/黄沙
    /// </summary>
    public sealed class Drops_黄沙_98c5b0fe : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黄沙");


            registry.Drops.Register(table);
        }
    }
}
