using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑龙钳虫.txt
    /// Key：Drops/黑龙钳虫
    /// </summary>
    public sealed class Drops_黑龙钳虫_9d6a8473 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑龙钳虫");


            registry.Drops.Register(table);
        }
    }
}
