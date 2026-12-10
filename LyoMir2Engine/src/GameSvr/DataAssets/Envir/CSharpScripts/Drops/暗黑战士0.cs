using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/暗黑战士0.txt
    /// Key：Drops/暗黑战士0
    /// </summary>
    public sealed class Drops_暗黑战士0_0a0c255c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/暗黑战士0");


            registry.Drops.Register(table);
        }
    }
}
