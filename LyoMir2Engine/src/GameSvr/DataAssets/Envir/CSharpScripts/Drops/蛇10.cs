using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/蛇10.txt
    /// Key：Drops/蛇10
    /// </summary>
    public sealed class Drops_蛇10_0b48eade : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/蛇10");


            registry.Drops.Register(table);
        }
    }
}
