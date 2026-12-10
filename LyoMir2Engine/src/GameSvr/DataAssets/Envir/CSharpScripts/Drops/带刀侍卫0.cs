using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/带刀侍卫0.txt
    /// Key：Drops/带刀侍卫0
    /// </summary>
    public sealed class Drops_带刀侍卫0_e95a1364 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/带刀侍卫0");


            registry.Drops.Register(table);
        }
    }
}
