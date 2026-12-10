using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/毒气蟾蜍.txt
    /// Key：Drops/毒气蟾蜍
    /// </summary>
    public sealed class Drops_毒气蟾蜍_952afec7 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/毒气蟾蜍");


            registry.Drops.Register(table);
        }
    }
}
