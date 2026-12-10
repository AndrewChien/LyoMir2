using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/寒冰魔王.txt
    /// Key：Drops/寒冰魔王
    /// </summary>
    public sealed class Drops_寒冰魔王_7c556790 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/寒冰魔王");


            registry.Drops.Register(table);
        }
    }
}
