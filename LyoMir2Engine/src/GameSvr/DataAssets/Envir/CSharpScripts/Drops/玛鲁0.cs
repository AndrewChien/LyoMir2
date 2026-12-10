using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/玛鲁0.txt
    /// Key：Drops/玛鲁0
    /// </summary>
    public sealed class Drops_玛鲁0_87c73634 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/玛鲁0");


            registry.Drops.Register(table);
        }
    }
}
