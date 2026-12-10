using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/冰原鬼尊0.txt
    /// Key：Drops/冰原鬼尊0
    /// </summary>
    public sealed class Drops_冰原鬼尊0_d0afeede : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/冰原鬼尊0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(5, 2000u));

            registry.Drops.Register(table);
        }
    }
}
