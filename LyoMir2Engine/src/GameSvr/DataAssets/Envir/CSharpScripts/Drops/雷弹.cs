using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/雷弹.txt
    /// Key：Drops/雷弹
    /// </summary>
    public sealed class Drops_雷弹_0bdb2de1 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/雷弹");


            registry.Drops.Register(table);
        }
    }
}
