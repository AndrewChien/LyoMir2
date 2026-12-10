using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/红毒蛇.txt
    /// Key：Drops/红毒蛇
    /// </summary>
    public sealed class Drops_红毒蛇_70da7d94 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/红毒蛇");


            registry.Drops.Register(table);
        }
    }
}
