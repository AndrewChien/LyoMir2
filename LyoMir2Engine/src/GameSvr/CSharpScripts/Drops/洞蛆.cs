using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/洞蛆.txt
    /// Key：Drops/洞蛆
    /// </summary>
    public sealed class Drops_洞蛆_b7a550a4 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/洞蛆");

            table.Drops.Add(DropEntryDefinition.GoldDrop(5, 100u));
            table.Drops.Add(DropEntryDefinition.Item(2, "蛆卵"));
            table.Drops.Add(DropEntryDefinition.Item(10, "蛆卵"));
            table.Drops.Add(DropEntryDefinition.Item(2, "遗物", questRequired: true));
            table.Drops.Add(DropEntryDefinition.Item(5, "水晶戒指", questRequired: true));

            registry.Drops.Register(table);
        }
    }
}
