using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/素狐.txt
    /// Key：Drops/素狐
    /// </summary>
    public sealed class Drops_素狐_4324aecc : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/素狐");

            table.Drops.Add(DropEntryDefinition.GoldDrop(20, 2500u));
            table.Drops.Add(DropEntryDefinition.Item(300, "炼狱"));
            table.Drops.Add(DropEntryDefinition.Item(300, "银蛇"));
            table.Drops.Add(DropEntryDefinition.Item(300, "魔杖"));
            table.Drops.Add(DropEntryDefinition.Item(300, "双极刀"));
            table.Drops.Add(DropEntryDefinition.Item(880, "裁决之杖"));
            table.Drops.Add(DropEntryDefinition.Item(880, "骨玉权杖"));
            table.Drops.Add(DropEntryDefinition.Item(880, "无极棍"));
            table.Drops.Add(DropEntryDefinition.Item(880, "暗黑刀"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "镇魂项链"));
            table.Drops.Add(DropEntryDefinition.Item(3200, "蓝狐项链"));
            table.Drops.Add(DropEntryDefinition.Item(5800, "悲月神瑛"));
            table.Drops.Add(DropEntryDefinition.Item(3200, "蓝狐套袖"));
            table.Drops.Add(DropEntryDefinition.Item(5800, "苍绸套袖"));
            table.Drops.Add(DropEntryDefinition.Item(3200, "蓝狐戒指"));
            table.Drops.Add(DropEntryDefinition.Item(5800, "素雪瑛环"));
            table.Drops.Add(DropEntryDefinition.Item(360, "紫绸靴"));
            table.Drops.Add(DropEntryDefinition.Item(580, "金刚腰带"));
            table.Drops.Add(DropEntryDefinition.Item(10, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(20, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(20, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(20, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(100, "道力药水"));
            table.Drops.Add(DropEntryDefinition.Item(100, "体力药水"));
            table.Drops.Add(DropEntryDefinition.Item(100, "疾风药水"));
            table.Drops.Add(DropEntryDefinition.Item(800, "精魂召唤术"));
            table.Drops.Add(DropEntryDefinition.Item(800, "迷魂术"));
            table.Drops.Add(DropEntryDefinition.Item(800, "净化术"));
            table.Drops.Add(DropEntryDefinition.Item(800, "诅咒术"));
            table.Drops.Add(DropEntryDefinition.Item(100, "狐月神珠"));

            registry.Drops.Register(table);
        }
    }
}
