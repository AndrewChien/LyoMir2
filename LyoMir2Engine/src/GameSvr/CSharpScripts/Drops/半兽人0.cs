using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/半兽人0.txt
    /// Key：Drops/半兽人0
    /// </summary>
    public sealed class Drops_半兽人0_8c31b753 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/半兽人0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(2, 2000u));

            registry.Drops.Register(table);
        }
    }
}
