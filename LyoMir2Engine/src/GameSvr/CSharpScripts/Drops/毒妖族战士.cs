using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/毒妖族战士.txt
    /// Key：Drops/毒妖族战士
    /// </summary>
    public sealed class Drops_毒妖族战士_aecbc2b3 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/毒妖族战士");


            registry.Drops.Register(table);
        }
    }
}
