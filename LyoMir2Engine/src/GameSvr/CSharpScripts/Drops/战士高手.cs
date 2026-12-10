using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/战士高手.txt
    /// Key：Drops/战士高手
    /// </summary>
    public sealed class Drops_战士高手_4f27336d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/战士高手");


            registry.Drops.Register(table);
        }
    }
}
