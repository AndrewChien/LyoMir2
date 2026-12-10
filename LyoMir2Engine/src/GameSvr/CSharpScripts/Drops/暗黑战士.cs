using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/暗黑战士.txt
    /// Key：Drops/暗黑战士
    /// </summary>
    public sealed class Drops_暗黑战士_e709d7f3 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/暗黑战士");


            registry.Drops.Register(table);
        }
    }
}
