using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/血毒鬼豚.txt
    /// Key：Drops/血毒鬼豚
    /// </summary>
    public sealed class Drops_血毒鬼豚_30e0d3db : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/血毒鬼豚");


            registry.Drops.Register(table);
        }
    }
}
