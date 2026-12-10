using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代火焰沃玛0.txt
    /// Key：Drops/古代火焰沃玛0
    /// </summary>
    public sealed class Drops_古代火焰沃玛0_20ffadff : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代火焰沃玛0");


            registry.Drops.Register(table);
        }
    }
}
