using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/狐月天珠.txt
    /// Key：Drops/狐月天珠
    /// </summary>
    public sealed class Drops_狐月天珠_135532cb : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/狐月天珠");

            table.Drops.Add(DropEntryDefinition.GoldDrop(30, 2500u));
            table.Drops.Add(DropEntryDefinition.Item(40, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(40, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(40, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(40, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(40, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(40, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(40, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(40, "强效太阳水"));

            registry.Drops.Register(table);
        }
    }
}
