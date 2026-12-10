using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/寒冰野人.txt
    /// Key：Drops/寒冰野人
    /// </summary>
    public sealed class Drops_寒冰野人_c1a793ac : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/寒冰野人");


            registry.Drops.Register(table);
        }
    }
}
