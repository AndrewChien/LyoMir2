using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/触龙神0.txt
    /// Key：Drops/触龙神0
    /// </summary>
    public sealed class Drops_触龙神0_b15dd35e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/触龙神0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 25000u));

            registry.Drops.Register(table);
        }
    }
}
