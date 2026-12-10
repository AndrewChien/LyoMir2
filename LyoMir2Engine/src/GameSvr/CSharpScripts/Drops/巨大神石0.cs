using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/巨大神石0.txt
    /// Key：Drops/巨大神石0
    /// </summary>
    public sealed class Drops_巨大神石0_7131b002 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/巨大神石0");


            registry.Drops.Register(table);
        }
    }
}
