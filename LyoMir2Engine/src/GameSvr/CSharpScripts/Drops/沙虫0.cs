using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/沙虫0.txt
    /// Key：Drops/沙虫0
    /// </summary>
    public sealed class Drops_沙虫0_2c458593 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/沙虫0");


            registry.Drops.Register(table);
        }
    }
}
