using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/白蛇.txt
    /// Key：Drops/白蛇
    /// </summary>
    public sealed class Drops_白蛇_b05e5bff : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/白蛇");

            table.Drops.Add(DropEntryDefinition.GoldDrop(5, 2000u));

            registry.Drops.Register(table);
        }
    }
}
