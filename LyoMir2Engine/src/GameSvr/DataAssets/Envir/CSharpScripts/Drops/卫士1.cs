using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/卫士1.txt
    /// Key：Drops/卫士1
    /// </summary>
    public sealed class Drops_卫士1_5f5cec29 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/卫士1");


            registry.Drops.Register(table);
        }
    }
}
