using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代沃玛勇士0.txt
    /// Key：Drops/古代沃玛勇士0
    /// </summary>
    public sealed class Drops_古代沃玛勇士0_71be6a7b : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代沃玛勇士0");


            registry.Drops.Register(table);
        }
    }
}
