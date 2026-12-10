using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑龙祖玛弓箭手.txt
    /// Key：Drops/黑龙祖玛弓箭手
    /// </summary>
    public sealed class Drops_黑龙祖玛弓箭手_62f68bef : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑龙祖玛弓箭手");


            registry.Drops.Register(table);
        }
    }
}
