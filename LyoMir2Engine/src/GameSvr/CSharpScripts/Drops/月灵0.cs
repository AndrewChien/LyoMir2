using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/月灵0.txt
    /// Key：Drops/月灵0
    /// </summary>
    public sealed class Drops_月灵0_9f9ce336 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/月灵0");


            registry.Drops.Register(table);
        }
    }
}
