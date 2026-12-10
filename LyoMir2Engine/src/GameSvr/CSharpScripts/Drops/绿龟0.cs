using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/绿龟0.txt
    /// Key：Drops/绿龟0
    /// </summary>
    public sealed class Drops_绿龟0_be46a448 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/绿龟0");


            registry.Drops.Register(table);
        }
    }
}
