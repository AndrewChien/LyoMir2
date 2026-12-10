using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/战旗0.txt
    /// Key：Drops/战旗0
    /// </summary>
    public sealed class Drops_战旗0_eec6102d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/战旗0");


            registry.Drops.Register(table);
        }
    }
}
