using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/幽灵弓箭手0.txt
    /// Key：Drops/幽灵弓箭手0
    /// </summary>
    public sealed class Drops_幽灵弓箭手0_f1efe9bc : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/幽灵弓箭手0");


            registry.Drops.Register(table);
        }
    }
}
