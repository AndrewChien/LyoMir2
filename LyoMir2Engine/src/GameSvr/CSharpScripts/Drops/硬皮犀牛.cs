using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/硬皮犀牛.txt
    /// Key：Drops/硬皮犀牛
    /// </summary>
    public sealed class Drops_硬皮犀牛_5eb10969 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/硬皮犀牛");

            table.Drops.Add(DropEntryDefinition.GoldDrop(15, 2500u));
            table.Drops.Add(DropEntryDefinition.Item(15, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(15, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(25, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(25, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(50, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(50, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(30, "犀牛皮"));
            table.Drops.Add(DropEntryDefinition.Item(40, "大骨头"));

            registry.Drops.Register(table);
        }
    }
}
