using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/猎鹰0.txt
    /// Key：Drops/猎鹰0
    /// </summary>
    public sealed class Drops_猎鹰0_353af0e7 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/猎鹰0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(5, 5000u));
            table.Drops.Add(DropEntryDefinition.Item(1, "体力恢复药"));
            table.Drops.Add(DropEntryDefinition.Item(1, "魔力恢复药"));
            table.Drops.Add(DropEntryDefinition.Item(5, "体力恢复药"));
            table.Drops.Add(DropEntryDefinition.Item(5, "魔力恢复药"));
            table.Drops.Add(DropEntryDefinition.Item(1, "回城卷"));
            table.Drops.Add(DropEntryDefinition.Item(1, "回城卷"));
            table.Drops.Add(DropEntryDefinition.Item(1, "回城卷"));
            table.Drops.Add(DropEntryDefinition.Item(2, "回城卷"));
            table.Drops.Add(DropEntryDefinition.Item(2, "回城卷"));
            table.Drops.Add(DropEntryDefinition.Item(10, "猎鹰蛋"));
            table.Drops.Add(DropEntryDefinition.Item(10, "猎鹰蛋"));

            registry.Drops.Register(table);
        }
    }
}
