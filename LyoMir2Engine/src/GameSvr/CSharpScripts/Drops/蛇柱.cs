using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/蛇柱.txt
    /// Key：Drops/蛇柱
    /// </summary>
    public sealed class Drops_蛇柱_5fe3a630 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/蛇柱");


            registry.Drops.Register(table);
        }
    }
}
