using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/刺客高手.txt
    /// Key：Drops/刺客高手
    /// </summary>
    public sealed class Drops_刺客高手_83ab220e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/刺客高手");


            registry.Drops.Register(table);
        }
    }
}
