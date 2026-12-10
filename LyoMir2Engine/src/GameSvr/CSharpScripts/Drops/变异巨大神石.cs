using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/变异巨大神石.txt
    /// Key：Drops/变异巨大神石
    /// </summary>
    public sealed class Drops_变异巨大神石_e9fe5a73 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/变异巨大神石");


            registry.Drops.Register(table);
        }
    }
}
