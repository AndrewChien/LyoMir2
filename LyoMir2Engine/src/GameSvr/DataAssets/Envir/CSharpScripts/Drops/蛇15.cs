using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/蛇15.txt
    /// Key：Drops/蛇15
    /// </summary>
    public sealed class Drops_蛇15_cec4ed63 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/蛇15");


            registry.Drops.Register(table);
        }
    }
}
