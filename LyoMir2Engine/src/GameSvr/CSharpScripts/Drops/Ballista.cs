using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/Ballista.txt
    /// Key：Drops/Ballista
    /// </summary>
    public sealed class Drops_Ballista_267ef8fd : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/Ballista");


            registry.Drops.Register(table);
        }
    }
}
