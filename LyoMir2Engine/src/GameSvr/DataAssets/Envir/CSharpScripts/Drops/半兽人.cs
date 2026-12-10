using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/半兽人.txt
    /// Key：Drops/半兽人
    /// </summary>
    public sealed class Drops_半兽人_91673c31 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/半兽人");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 300u));

            registry.Drops.Register(table);
        }
    }
}
