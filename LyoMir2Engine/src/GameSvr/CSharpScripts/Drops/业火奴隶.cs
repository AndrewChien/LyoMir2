using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/业火奴隶.txt
    /// Key：Drops/业火奴隶
    /// </summary>
    public sealed class Drops_业火奴隶_c33949d2 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/业火奴隶");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 1000u));

            registry.Drops.Register(table);
        }
    }
}
