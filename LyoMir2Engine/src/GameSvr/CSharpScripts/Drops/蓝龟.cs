using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/蓝龟.txt
    /// Key：Drops/蓝龟
    /// </summary>
    public sealed class Drops_蓝龟_2a84244e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/蓝龟");


            registry.Drops.Register(table);
        }
    }
}
