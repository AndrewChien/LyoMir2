using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/祖玛雕像2.txt
    /// Key：Drops/祖玛雕像2
    /// </summary>
    public sealed class Drops_祖玛雕像2_19c6c7ec : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/祖玛雕像2");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 500u));

            registry.Drops.Register(table);
        }
    }
}
