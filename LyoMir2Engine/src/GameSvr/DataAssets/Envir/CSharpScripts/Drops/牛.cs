using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/牛.txt
    /// Key：Drops/牛
    /// </summary>
    public sealed class Drops_牛_6f3d918c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/牛");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 100u));
            table.Drops.Add(DropEntryDefinition.Item(5, "牛肉"));
            table.Drops.Add(DropEntryDefinition.Item(10, "牛肉"));

            registry.Drops.Register(table);
        }
    }
}
