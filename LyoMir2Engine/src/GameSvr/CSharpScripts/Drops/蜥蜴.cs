using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/蜥蜴.txt
    /// Key：Drops/蜥蜴
    /// </summary>
    public sealed class Drops_蜥蜴_f3ed1e9e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/蜥蜴");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 2000u));

            registry.Drops.Register(table);
        }
    }
}
