using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/驯鹿.txt
    /// Key：Drops/驯鹿
    /// </summary>
    public sealed class Drops_驯鹿_aed880fc : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/驯鹿");


            registry.Drops.Register(table);
        }
    }
}
