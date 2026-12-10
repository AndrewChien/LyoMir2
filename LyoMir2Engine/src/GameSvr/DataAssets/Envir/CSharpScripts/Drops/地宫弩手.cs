using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/地宫弩手.txt
    /// Key：Drops/地宫弩手
    /// </summary>
    public sealed class Drops_地宫弩手_9627b73d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/地宫弩手");


            registry.Drops.Register(table);
        }
    }
}
