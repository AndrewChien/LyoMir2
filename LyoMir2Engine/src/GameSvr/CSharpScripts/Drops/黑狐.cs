using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑狐.txt
    /// Key：Drops/黑狐
    /// </summary>
    public sealed class Drops_黑狐_1387b58a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑狐");

            table.Drops.Add(DropEntryDefinition.GoldDrop(20, 2500u));
            table.Drops.Add(DropEntryDefinition.Item(300, "炼狱"));
            table.Drops.Add(DropEntryDefinition.Item(300, "银蛇"));
            table.Drops.Add(DropEntryDefinition.Item(300, "魔杖"));
            table.Drops.Add(DropEntryDefinition.Item(300, "双极刀"));
            table.Drops.Add(DropEntryDefinition.Item(880, "裁决之杖"));
            table.Drops.Add(DropEntryDefinition.Item(880, "骨玉权杖"));
            table.Drops.Add(DropEntryDefinition.Item(880, "无极棍"));
            table.Drops.Add(DropEntryDefinition.Item(880, "暗黑刀"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "水波颈饰"));
            table.Drops.Add(DropEntryDefinition.Item(3200, "黑狐项链"));
            table.Drops.Add(DropEntryDefinition.Item(5800, "黑月神瑛"));
            table.Drops.Add(DropEntryDefinition.Item(3200, "黑狐套袖"));
            table.Drops.Add(DropEntryDefinition.Item(5800, "黑月套袖"));
            table.Drops.Add(DropEntryDefinition.Item(3200, "黑狐戒指"));
            table.Drops.Add(DropEntryDefinition.Item(5800, "墨素瑛环"));
            table.Drops.Add(DropEntryDefinition.Item(380, "避魂靴"));
            table.Drops.Add(DropEntryDefinition.Item(580, "白虎避难靴"));
            table.Drops.Add(DropEntryDefinition.Item(500, "青铜腰带"));
            table.Drops.Add(DropEntryDefinition.Item(500, "钢铁腰带"));
            table.Drops.Add(DropEntryDefinition.Item(10, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(20, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(20, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(20, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(100, "破坏药水"));
            table.Drops.Add(DropEntryDefinition.Item(100, "体力药水"));
            table.Drops.Add(DropEntryDefinition.Item(100, "疾风药水"));
            table.Drops.Add(DropEntryDefinition.Item(100, "狐月神珠"));
            table.Drops.Add(DropEntryDefinition.Item(600, "捕绳剑"));
            table.Drops.Add(DropEntryDefinition.Item(200, "双龙斩"));
            table.Drops.Add(DropEntryDefinition.Item(600, "狮子吼"));
            table.Drops.Add(DropEntryDefinition.Item(200, "月影术"));
            table.Drops.Add(DropEntryDefinition.Item(800, "空破闪"));
            table.Drops.Add(DropEntryDefinition.Item(800, "吸气"));

            registry.Drops.Register(table);
        }
    }
}
