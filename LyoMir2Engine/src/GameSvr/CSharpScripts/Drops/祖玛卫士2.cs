using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/祖玛卫士2.txt
    /// Key：Drops/祖玛卫士2
    /// </summary>
    public sealed class Drops_祖玛卫士2_a1865ce8 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/祖玛卫士2");

            table.Drops.Add(DropEntryDefinition.GoldDrop(1, 5000u));

            registry.Drops.Register(table);
        }
    }
}
