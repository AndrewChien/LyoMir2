using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/蛛帝0.txt
    /// Key：Drops/蛛帝0
    /// </summary>
    public sealed class Drops_蛛帝0_2f2cb774 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/蛛帝0");


            registry.Drops.Register(table);
        }
    }
}
