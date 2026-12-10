using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/神兽1.txt
    /// Key：Drops/神兽1
    /// </summary>
    public sealed class Drops_神兽1_07284843 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/神兽1");

            table.Drops.Add(DropEntryDefinition.GoldDrop(1, 50u));

            registry.Drops.Register(table);
        }
    }
}
