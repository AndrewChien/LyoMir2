using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/寒冰守将.txt
    /// Key：Drops/寒冰守将
    /// </summary>
    public sealed class Drops_寒冰守将_f34d4dca : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/寒冰守将");


            registry.Drops.Register(table);
        }
    }
}
