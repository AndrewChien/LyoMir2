using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/鬼浮石.txt
    /// Key：Drops/鬼浮石
    /// </summary>
    public sealed class Drops_鬼浮石_2f16ae5e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/鬼浮石");


            registry.Drops.Register(table);
        }
    }
}
