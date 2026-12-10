using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/沙暴风.txt
    /// Key：Drops/沙暴风
    /// </summary>
    public sealed class Drops_沙暴风_9cc4c71a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/沙暴风");


            registry.Drops.Register(table);
        }
    }
}
