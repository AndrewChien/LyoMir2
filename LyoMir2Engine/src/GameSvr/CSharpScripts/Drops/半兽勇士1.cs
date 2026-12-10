using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/半兽勇士1.txt
    /// Key：Drops/半兽勇士1
    /// </summary>
    public sealed class Drops_半兽勇士1_a0b04e71 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/半兽勇士1");

            table.Drops.Add(DropEntryDefinition.Item(100, "神秘戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "神秘手镯"));
            table.Drops.Add(DropEntryDefinition.Item(100, "神秘头盔"));

            registry.Drops.Register(table);
        }
    }
}
