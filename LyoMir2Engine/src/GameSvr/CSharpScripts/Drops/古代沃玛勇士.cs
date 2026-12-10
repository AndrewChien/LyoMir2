using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代沃玛勇士.txt
    /// Key：Drops/古代沃玛勇士
    /// </summary>
    public sealed class Drops_古代沃玛勇士_32a03298 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代沃玛勇士");


            registry.Drops.Register(table);
        }
    }
}
