using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/鸟人像0.txt
    /// Key：Drops/鸟人像0
    /// </summary>
    public sealed class Drops_鸟人像0_cc1e64f3 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/鸟人像0");


            registry.Drops.Register(table);
        }
    }
}
