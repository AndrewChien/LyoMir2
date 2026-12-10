using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑暗精灵.txt
    /// Key：Drops/黑暗精灵
    /// </summary>
    public sealed class Drops_黑暗精灵_dfa9b5f7 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑暗精灵");


            registry.Drops.Register(table);
        }
    }
}
