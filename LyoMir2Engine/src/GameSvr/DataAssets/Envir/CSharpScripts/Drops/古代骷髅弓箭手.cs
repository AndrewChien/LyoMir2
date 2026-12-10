using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代骷髅弓箭手.txt
    /// Key：Drops/古代骷髅弓箭手
    /// </summary>
    public sealed class Drops_古代骷髅弓箭手_84a4047c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代骷髅弓箭手");

            table.Drops.Add(DropEntryDefinition.GoldDrop(1, 50u));

            registry.Drops.Register(table);
        }
    }
}
