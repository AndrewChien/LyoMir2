using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/栅栏门.txt
    /// Key：Drops/栅栏门
    /// </summary>
    public sealed class Drops_栅栏门_6884193a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/栅栏门");


            registry.Drops.Register(table);
        }
    }
}
