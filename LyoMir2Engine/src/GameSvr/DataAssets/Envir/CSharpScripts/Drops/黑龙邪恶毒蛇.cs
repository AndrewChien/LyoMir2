using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑龙邪恶毒蛇.txt
    /// Key：Drops/黑龙邪恶毒蛇
    /// </summary>
    public sealed class Drops_黑龙邪恶毒蛇_fd4ab531 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑龙邪恶毒蛇");


            registry.Drops.Register(table);
        }
    }
}
