using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/羊0.txt
    /// Key：Drops/羊0
    /// </summary>
    public sealed class Drops_羊0_e9204bba : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/羊0");


            registry.Drops.Register(table);
        }
    }
}
