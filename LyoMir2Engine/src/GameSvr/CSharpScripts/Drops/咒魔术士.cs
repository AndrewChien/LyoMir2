using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/咒魔术士.txt
    /// Key：Drops/咒魔术士
    /// </summary>
    public sealed class Drops_咒魔术士_d15ad3f8 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/咒魔术士");

            table.Drops.Add(DropEntryDefinition.GoldDrop(5, 3000u));
            table.Drops.Add(DropEntryDefinition.Item(2, "咒魔术士的杖", questRequired: true));
            table.Drops.Add(DropEntryDefinition.Item(2, "异常咒魔珠", questRequired: true));
            table.Drops.Add(DropEntryDefinition.Item(3, "咒魔神秘石", questRequired: true));

            registry.Drops.Register(table);
        }
    }
}
