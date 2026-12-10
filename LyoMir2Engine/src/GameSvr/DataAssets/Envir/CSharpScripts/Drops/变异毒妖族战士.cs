using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/变异毒妖族战士.txt
    /// Key：Drops/变异毒妖族战士
    /// </summary>
    public sealed class Drops_变异毒妖族战士_c9d40053 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/变异毒妖族战士");


            registry.Drops.Register(table);
        }
    }
}
