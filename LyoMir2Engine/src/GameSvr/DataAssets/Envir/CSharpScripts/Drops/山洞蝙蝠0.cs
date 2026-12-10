using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/山洞蝙蝠0.txt
    /// Key：Drops/山洞蝙蝠0
    /// </summary>
    public sealed class Drops_山洞蝙蝠0_fd9d20d5 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/山洞蝙蝠0");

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
            table.Drops.Add(DropEntryDefinition.Item(2, "蝙蝠牙", questRequired: true));
            table.Drops.Add(DropEntryDefinition.Item(2, "蝙蝠翅膀", questRequired: true));

            registry.Drops.Register(table);
        }
    }
}
