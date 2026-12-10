using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/寒冰魔王0.txt
    /// Key：Drops/寒冰魔王0
    /// </summary>
    public sealed class Drops_寒冰魔王0_9b659293 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/寒冰魔王0");


            registry.Drops.Register(table);
        }
    }
}
