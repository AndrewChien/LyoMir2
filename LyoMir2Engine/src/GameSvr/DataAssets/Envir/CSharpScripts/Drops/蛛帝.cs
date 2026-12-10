using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/蛛帝.txt
    /// Key：Drops/蛛帝
    /// </summary>
    public sealed class Drops_蛛帝_9dd77fd2 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/蛛帝");


            registry.Drops.Register(table);
        }
    }
}
