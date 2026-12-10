using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑暗亡灵.txt
    /// Key：Drops/黑暗亡灵
    /// </summary>
    public sealed class Drops_黑暗亡灵_5e29b362 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑暗亡灵");


            registry.Drops.Register(table);
        }
    }
}
