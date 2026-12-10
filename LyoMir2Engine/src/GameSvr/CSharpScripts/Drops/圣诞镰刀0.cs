using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/圣诞镰刀0.txt
    /// Key：Drops/圣诞镰刀0
    /// </summary>
    public sealed class Drops_圣诞镰刀0_36ac4a7f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/圣诞镰刀0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 100u));

            registry.Drops.Register(table);
        }
    }
}
