using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/寿龟0.txt
    /// Key：Drops/寿龟0
    /// </summary>
    public sealed class Drops_寿龟0_b61a9e41 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/寿龟0");


            registry.Drops.Register(table);
        }
    }
}
