using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/暗之沙虫.txt
    /// Key：Drops/暗之沙虫
    /// </summary>
    public sealed class Drops_暗之沙虫_9b4977f9 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/暗之沙虫");


            registry.Drops.Register(table);
        }
    }
}
