using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代祖玛弓箭手.txt
    /// Key：Drops/古代祖玛弓箭手
    /// </summary>
    public sealed class Drops_古代祖玛弓箭手_8f0e648e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代祖玛弓箭手");


            registry.Drops.Register(table);
        }
    }
}
