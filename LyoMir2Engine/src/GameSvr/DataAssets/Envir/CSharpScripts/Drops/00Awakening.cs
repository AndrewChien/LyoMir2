using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/00Awakening.txt
    /// Key：Drops/00Awakening
    /// </summary>
    public sealed class Drops_00Awakening_6ef230c7 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/00Awakening");

            table.Drops.Add(DropEntryDefinition.Item(25, "攻击雕文0"));
            table.Drops.Add(DropEntryDefinition.Item(25, "攻击雕文1"));
            table.Drops.Add(DropEntryDefinition.Item(25, "攻击雕文2"));
            table.Drops.Add(DropEntryDefinition.Item(25, "攻击雕文3"));
            table.Drops.Add(DropEntryDefinition.Item(25, "魔法雕文0"));
            table.Drops.Add(DropEntryDefinition.Item(25, "魔法雕文1"));
            table.Drops.Add(DropEntryDefinition.Item(25, "魔法雕文2"));
            table.Drops.Add(DropEntryDefinition.Item(25, "魔法雕文3"));
            table.Drops.Add(DropEntryDefinition.Item(25, "道术雕文0"));
            table.Drops.Add(DropEntryDefinition.Item(25, "道术雕文1"));
            table.Drops.Add(DropEntryDefinition.Item(25, "道术雕文2"));
            table.Drops.Add(DropEntryDefinition.Item(25, "道术雕文3"));
            table.Drops.Add(DropEntryDefinition.Item(25, "防御雕文0"));
            table.Drops.Add(DropEntryDefinition.Item(25, "防御雕文1"));
            table.Drops.Add(DropEntryDefinition.Item(25, "防御雕文2"));
            table.Drops.Add(DropEntryDefinition.Item(25, "防御雕文3"));
            table.Drops.Add(DropEntryDefinition.Item(25, "魔御雕文0"));
            table.Drops.Add(DropEntryDefinition.Item(25, "魔御雕文1"));
            table.Drops.Add(DropEntryDefinition.Item(25, "魔御雕文2"));
            table.Drops.Add(DropEntryDefinition.Item(25, "魔御雕文3"));
            table.Drops.Add(DropEntryDefinition.Item(25, "体力雕文0"));
            table.Drops.Add(DropEntryDefinition.Item(25, "体力雕文1"));
            table.Drops.Add(DropEntryDefinition.Item(25, "体力雕文2"));
            table.Drops.Add(DropEntryDefinition.Item(25, "体力雕文3"));
            table.Drops.Add(DropEntryDefinition.Item(25, "觉醒之魂0"));
            table.Drops.Add(DropEntryDefinition.Item(25, "觉醒之魂1"));
            table.Drops.Add(DropEntryDefinition.Item(25, "觉醒之魂2"));
            table.Drops.Add(DropEntryDefinition.Item(25, "觉醒之魂3"));

            registry.Drops.Register(table);
        }
    }
}
