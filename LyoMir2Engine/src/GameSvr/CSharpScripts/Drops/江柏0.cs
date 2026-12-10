using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/江柏0.txt
    /// Key：Drops/江柏0
    /// </summary>
    public sealed class Drops_江柏0_02ba91fc : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/江柏0");


            registry.Drops.Register(table);
        }
    }
}
