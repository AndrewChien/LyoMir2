using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/冰焰鬼法.txt
    /// Key：Drops/冰焰鬼法
    /// </summary>
    public sealed class Drops_冰焰鬼法_59ff21c4 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/冰焰鬼法");


            registry.Drops.Register(table);
        }
    }
}
