using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/幽灵弓箭手.txt
    /// Key：Drops/幽灵弓箭手
    /// </summary>
    public sealed class Drops_幽灵弓箭手_9f4f2726 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/幽灵弓箭手");


            registry.Drops.Register(table);
        }
    }
}
