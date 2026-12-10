using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/如何树.txt
    /// Key：Drops/如何树
    /// </summary>
    public sealed class Drops_如何树_bbde1c7b : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/如何树");


            registry.Drops.Register(table);
        }
    }
}
