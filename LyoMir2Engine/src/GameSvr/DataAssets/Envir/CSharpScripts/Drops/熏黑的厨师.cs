using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/熏黑的厨师.txt
    /// Key：Drops/熏黑的厨师
    /// </summary>
    public sealed class Drops_熏黑的厨师_089b5ddf : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/熏黑的厨师");


            registry.Drops.Register(table);
        }
    }
}
