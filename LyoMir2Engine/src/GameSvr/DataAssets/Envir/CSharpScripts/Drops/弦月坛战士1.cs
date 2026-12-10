using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/弦月坛战士1.txt
    /// Key：Drops/弦月坛战士1
    /// </summary>
    public sealed class Drops_弦月坛战士1_40b1fb1a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/弦月坛战士1");


            registry.Drops.Register(table);
        }
    }
}
