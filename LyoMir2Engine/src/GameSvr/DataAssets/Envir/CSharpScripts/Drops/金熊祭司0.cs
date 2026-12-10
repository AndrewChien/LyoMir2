using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/金熊祭司0.txt
    /// Key：Drops/金熊祭司0
    /// </summary>
    public sealed class Drops_金熊祭司0_6cc0769a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/金熊祭司0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 5000u));

            registry.Drops.Register(table);
        }
    }
}
