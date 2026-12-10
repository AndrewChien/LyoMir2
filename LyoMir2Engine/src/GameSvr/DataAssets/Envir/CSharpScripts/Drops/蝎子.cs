using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/蝎子.txt
    /// Key：Drops/蝎子
    /// </summary>
    public sealed class Drops_蝎子_f103be1e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/蝎子");

            table.Drops.Add(DropEntryDefinition.GoldDrop(5, 100u));
            table.Drops.Add(DropEntryDefinition.Item(3, "蝎子尾巴"));

            registry.Drops.Register(table);
        }
    }
}
