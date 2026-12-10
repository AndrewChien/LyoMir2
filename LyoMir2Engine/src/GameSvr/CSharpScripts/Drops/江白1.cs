using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/江白1.txt
    /// Key：Drops/江白1
    /// </summary>
    public sealed class Drops_江白1_8d1eabaa : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/江白1");


            registry.Drops.Register(table);
        }
    }
}
