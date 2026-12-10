using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/火焰鬼法.txt
    /// Key：Drops/火焰鬼法
    /// </summary>
    public sealed class Drops_火焰鬼法_56c615e2 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/火焰鬼法");


            registry.Drops.Register(table);
        }
    }
}
