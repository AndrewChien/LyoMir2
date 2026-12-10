using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/玄冰守护将.txt
    /// Key：Drops/玄冰守护将
    /// </summary>
    public sealed class Drops_玄冰守护将_b32f482f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/玄冰守护将");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 1000u));

            registry.Drops.Register(table);
        }
    }
}
