using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/神兽.txt
    /// Key：Drops/神兽
    /// </summary>
    public sealed class Drops_神兽_64ae9261 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/神兽");

            table.Drops.Add(DropEntryDefinition.GoldDrop(1, 50u));

            registry.Drops.Register(table);
        }
    }
}
