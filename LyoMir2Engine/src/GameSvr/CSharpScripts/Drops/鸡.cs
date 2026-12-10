using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/鸡.txt
    /// Key：Drops/鸡
    /// </summary>
    public sealed class Drops_鸡_4678f100 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/鸡");

            table.Drops.Add(DropEntryDefinition.Item(5, "鸡肉"));
            table.Drops.Add(DropEntryDefinition.Item(15, "鸡肉"));
            table.Drops.Add(DropEntryDefinition.Item(20, "羽毛"));

            registry.Drops.Register(table);
        }
    }
}
