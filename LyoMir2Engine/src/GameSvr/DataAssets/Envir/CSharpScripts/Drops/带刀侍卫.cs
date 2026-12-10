using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/带刀侍卫.txt
    /// Key：Drops/带刀侍卫
    /// </summary>
    public sealed class Drops_带刀侍卫_915ce753 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/带刀侍卫");


            registry.Drops.Register(table);
        }
    }
}
