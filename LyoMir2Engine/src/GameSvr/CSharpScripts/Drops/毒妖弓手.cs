using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/毒妖弓手.txt
    /// Key：Drops/毒妖弓手
    /// </summary>
    public sealed class Drops_毒妖弓手_c4b19b65 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/毒妖弓手");


            registry.Drops.Register(table);
        }
    }
}
