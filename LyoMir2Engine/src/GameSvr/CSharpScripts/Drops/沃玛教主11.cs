using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/沃玛教主11.txt
    /// Key：Drops/沃玛教主11
    /// </summary>
    public sealed class Drops_沃玛教主11_552b536c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/沃玛教主11");

            table.Drops.Add(DropEntryDefinition.GoldDrop(1, 15000u));

            registry.Drops.Register(table);
        }
    }
}
