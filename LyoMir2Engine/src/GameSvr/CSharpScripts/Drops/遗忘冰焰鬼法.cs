using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/遗忘冰焰鬼法.txt
    /// Key：Drops/遗忘冰焰鬼法
    /// </summary>
    public sealed class Drops_遗忘冰焰鬼法_ed75b3d6 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/遗忘冰焰鬼法");


            registry.Drops.Register(table);
        }
    }
}
