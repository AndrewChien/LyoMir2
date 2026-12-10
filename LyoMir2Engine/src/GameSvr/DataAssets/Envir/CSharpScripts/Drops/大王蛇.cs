using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/大王蛇.txt
    /// Key：Drops/大王蛇
    /// </summary>
    public sealed class Drops_大王蛇_9060ceec : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/大王蛇");


            registry.Drops.Register(table);
        }
    }
}
