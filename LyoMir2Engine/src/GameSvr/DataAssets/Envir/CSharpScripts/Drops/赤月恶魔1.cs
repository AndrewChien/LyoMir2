using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/赤月恶魔1.txt
    /// Key：Drops/赤月恶魔1
    /// </summary>
    public sealed class Drops_赤月恶魔1_f284e687 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/赤月恶魔1");

            table.Drops.Add(DropEntryDefinition.Item(1, "恶魔碎片", questRequired: true));

            registry.Drops.Register(table);
        }
    }
}
