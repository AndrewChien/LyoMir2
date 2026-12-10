using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/白蛇0.txt
    /// Key：Drops/白蛇0
    /// </summary>
    public sealed class Drops_白蛇0_9ba8d899 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/白蛇0");


            registry.Drops.Register(table);
        }
    }
}
