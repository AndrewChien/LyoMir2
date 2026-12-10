using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/毒妖族战士1.txt
    /// Key：Drops/毒妖族战士1
    /// </summary>
    public sealed class Drops_毒妖族战士1_0e96f475 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/毒妖族战士1");


            registry.Drops.Register(table);
        }
    }
}
