using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/幽灵船员0.txt
    /// Key：Drops/幽灵船员0
    /// </summary>
    public sealed class Drops_幽灵船员0_a4d07b1a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/幽灵船员0");


            registry.Drops.Register(table);
        }
    }
}
