using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/宝藏盒.txt
    /// Key：Drops/宝藏盒
    /// </summary>
    public sealed class Drops_宝藏盒_00ec183d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/宝藏盒");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 500u));

            registry.Drops.Register(table);
        }
    }
}
