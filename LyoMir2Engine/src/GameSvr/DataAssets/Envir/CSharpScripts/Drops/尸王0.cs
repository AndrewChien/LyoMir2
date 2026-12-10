using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/尸王0.txt
    /// Key：Drops/尸王0
    /// </summary>
    public sealed class Drops_尸王0_9a8e1afd : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/尸王0");


            registry.Drops.Register(table);
        }
    }
}
