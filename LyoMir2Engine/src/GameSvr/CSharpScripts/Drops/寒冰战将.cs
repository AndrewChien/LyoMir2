using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/寒冰战将.txt
    /// Key：Drops/寒冰战将
    /// </summary>
    public sealed class Drops_寒冰战将_2ba4cc5c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/寒冰战将");


            registry.Drops.Register(table);
        }
    }
}
