using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代沃玛战将.txt
    /// Key：Drops/古代沃玛战将
    /// </summary>
    public sealed class Drops_古代沃玛战将_73f52a4c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代沃玛战将");


            registry.Drops.Register(table);
        }
    }
}
