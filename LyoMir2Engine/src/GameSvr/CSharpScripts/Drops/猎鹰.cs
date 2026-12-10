using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/猎鹰.txt
    /// Key：Drops/猎鹰
    /// </summary>
    public sealed class Drops_猎鹰_9b5eef47 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/猎鹰");

            table.Drops.Add(DropEntryDefinition.GoldDrop(5, 50u));
            table.Drops.Add(DropEntryDefinition.Item(5, "体力恢复药"));
            table.Drops.Add(DropEntryDefinition.Item(5, "魔力恢复药"));
            table.Drops.Add(DropEntryDefinition.Item(50, "回城卷"));
            table.Drops.Add(DropEntryDefinition.Item(40, "回城卷"));
            table.Drops.Add(DropEntryDefinition.Item(50, "回城卷"));
            table.Drops.Add(DropEntryDefinition.Item(100, "猎鹰蛋"));
            table.Drops.Add(DropEntryDefinition.Item(100, "猎鹰蛋"));

            registry.Drops.Register(table);
        }
    }
}
