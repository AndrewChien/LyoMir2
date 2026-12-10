using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/蛇13.txt
    /// Key：Drops/蛇13
    /// </summary>
    public sealed class Drops_蛇13_3bf9135c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/蛇13");


            registry.Drops.Register(table);
        }
    }
}
