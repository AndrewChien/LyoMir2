using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/地宫弩弓手0.txt
    /// Key：Drops/地宫弩弓手0
    /// </summary>
    public sealed class Drops_地宫弩弓手0_55c42b67 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/地宫弩弓手0");


            registry.Drops.Register(table);
        }
    }
}
