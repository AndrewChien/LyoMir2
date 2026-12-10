using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/焰弹.txt
    /// Key：Drops/焰弹
    /// </summary>
    public sealed class Drops_焰弹_985d78ce : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/焰弹");


            registry.Drops.Register(table);
        }
    }
}
