using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/圣诞镰刀.txt
    /// Key：Drops/圣诞镰刀
    /// </summary>
    public sealed class Drops_圣诞镰刀_5c3e9258 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/圣诞镰刀");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 100u));

            registry.Drops.Register(table);
        }
    }
}
