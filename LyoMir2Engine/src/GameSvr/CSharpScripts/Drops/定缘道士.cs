using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/定缘道士.txt
    /// Key：Drops/定缘道士
    /// </summary>
    public sealed class Drops_定缘道士_0331fa06 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/定缘道士");


            registry.Drops.Register(table);
        }
    }
}
