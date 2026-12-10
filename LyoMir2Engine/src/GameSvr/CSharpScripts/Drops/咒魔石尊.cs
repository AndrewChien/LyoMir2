using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/咒魔石尊.txt
    /// Key：Drops/咒魔石尊
    /// </summary>
    public sealed class Drops_咒魔石尊_c0e90961 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/咒魔石尊");

            table.Drops.Add(DropEntryDefinition.GoldDrop(1, 15000u));

            registry.Drops.Register(table);
        }
    }
}
