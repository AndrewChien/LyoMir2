using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/大王蛇0.txt
    /// Key：Drops/大王蛇0
    /// </summary>
    public sealed class Drops_大王蛇0_17f6471b : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/大王蛇0");


            registry.Drops.Register(table);
        }
    }
}
