using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/冰蛇.txt
    /// Key：Drops/冰蛇
    /// </summary>
    public sealed class Drops_冰蛇_bfbd5dd7 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/冰蛇");


            registry.Drops.Register(table);
        }
    }
}
