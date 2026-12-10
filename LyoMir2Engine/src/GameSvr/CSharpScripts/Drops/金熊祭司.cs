using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/金熊祭司.txt
    /// Key：Drops/金熊祭司
    /// </summary>
    public sealed class Drops_金熊祭司_4b590f0b : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/金熊祭司");

            table.Drops.Add(DropEntryDefinition.GoldDrop(20, 5000u));

            registry.Drops.Register(table);
        }
    }
}
