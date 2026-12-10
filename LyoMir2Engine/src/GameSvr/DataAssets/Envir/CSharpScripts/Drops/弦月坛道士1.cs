using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/弦月坛道士1.txt
    /// Key：Drops/弦月坛道士1
    /// </summary>
    public sealed class Drops_弦月坛道士1_f4a1b57c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/弦月坛道士1");


            registry.Drops.Register(table);
        }
    }
}
