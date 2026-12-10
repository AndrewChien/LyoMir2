using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/寒冰野人0.txt
    /// Key：Drops/寒冰野人0
    /// </summary>
    public sealed class Drops_寒冰野人0_60527c83 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/寒冰野人0");


            registry.Drops.Register(table);
        }
    }
}
