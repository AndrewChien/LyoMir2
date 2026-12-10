using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/红毒蛇0.txt
    /// Key：Drops/红毒蛇0
    /// </summary>
    public sealed class Drops_红毒蛇0_0822f3ec : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/红毒蛇0");


            registry.Drops.Register(table);
        }
    }
}
