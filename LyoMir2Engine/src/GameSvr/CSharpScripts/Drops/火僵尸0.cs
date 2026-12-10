using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/火僵尸0.txt
    /// Key：Drops/火僵尸0
    /// </summary>
    public sealed class Drops_火僵尸0_baf8025d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/火僵尸0");


            registry.Drops.Register(table);
        }
    }
}
