using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/00Blackstone.txt
    /// Key：Drops/00Blackstone
    /// </summary>
    public sealed class Drops_00Blackstone_ccd2dfea : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/00Blackstone");

            table.Drops.Add(DropEntryDefinition.Item(10, "黑色铁矿石"));

            registry.Drops.Register(table);
        }
    }
}
