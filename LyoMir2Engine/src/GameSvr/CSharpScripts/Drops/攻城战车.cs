using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/攻城战车.txt
    /// Key：Drops/攻城战车
    /// </summary>
    public sealed class Drops_攻城战车_9ea81fab : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/攻城战车");


            registry.Drops.Register(table);
        }
    }
}
