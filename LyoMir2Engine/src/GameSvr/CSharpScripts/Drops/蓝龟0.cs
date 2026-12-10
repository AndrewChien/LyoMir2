using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/蓝龟0.txt
    /// Key：Drops/蓝龟0
    /// </summary>
    public sealed class Drops_蓝龟0_63f08b4f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/蓝龟0");


            registry.Drops.Register(table);
        }
    }
}
