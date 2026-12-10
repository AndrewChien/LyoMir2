using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/山洞蝙蝠.txt
    /// Key：Drops/山洞蝙蝠
    /// </summary>
    public sealed class Drops_山洞蝙蝠_b2c157d1 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/山洞蝙蝠");

            table.Drops.Add(DropEntryDefinition.GoldDrop(5, 50u));
            table.Drops.Add(DropEntryDefinition.Item(5, "体力恢复药"));
            table.Drops.Add(DropEntryDefinition.Item(5, "魔力恢复药"));
            table.Drops.Add(DropEntryDefinition.Item(50, "回城卷"));
            table.Drops.Add(DropEntryDefinition.Item(40, "回城卷"));
            table.Drops.Add(DropEntryDefinition.Item(50, "回城卷"));
            table.Drops.Add(DropEntryDefinition.Item(2, "蝙蝠牙", questRequired: true));
            table.Drops.Add(DropEntryDefinition.Item(2, "蝙蝠翅膀", questRequired: true));

            registry.Drops.Register(table);
        }
    }
}
