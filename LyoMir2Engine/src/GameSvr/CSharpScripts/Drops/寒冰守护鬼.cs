using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/寒冰守护鬼.txt
    /// Key：Drops/寒冰守护鬼
    /// </summary>
    public sealed class Drops_寒冰守护鬼_23af667c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/寒冰守护鬼");


            registry.Drops.Register(table);
        }
    }
}
