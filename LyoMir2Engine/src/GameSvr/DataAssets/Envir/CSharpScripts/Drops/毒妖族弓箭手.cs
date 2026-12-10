using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/毒妖族弓箭手.txt
    /// Key：Drops/毒妖族弓箭手
    /// </summary>
    public sealed class Drops_毒妖族弓箭手_ac06bfa0 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/毒妖族弓箭手");


            registry.Drops.Register(table);
        }
    }
}
