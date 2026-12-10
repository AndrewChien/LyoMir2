using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/熏黑的厨师0.txt
    /// Key：Drops/熏黑的厨师0
    /// </summary>
    public sealed class Drops_熏黑的厨师0_42336379 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/熏黑的厨师0");


            registry.Drops.Register(table);
        }
    }
}
