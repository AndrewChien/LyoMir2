using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/刺客高手0.txt
    /// Key：Drops/刺客高手0
    /// </summary>
    public sealed class Drops_刺客高手0_549e31c0 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/刺客高手0");


            registry.Drops.Register(table);
        }
    }
}
