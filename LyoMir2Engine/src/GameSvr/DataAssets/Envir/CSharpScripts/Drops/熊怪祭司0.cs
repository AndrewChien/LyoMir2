using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/熊怪祭司0.txt
    /// Key：Drops/熊怪祭司0
    /// </summary>
    public sealed class Drops_熊怪祭司0_d71fbb5d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/熊怪祭司0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(20, 5000u));

            registry.Drops.Register(table);
        }
    }
}
