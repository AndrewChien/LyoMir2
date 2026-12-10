using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/巨大神石.txt
    /// Key：Drops/巨大神石
    /// </summary>
    public sealed class Drops_巨大神石_5e296776 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/巨大神石");


            registry.Drops.Register(table);
        }
    }
}
