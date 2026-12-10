using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/纳哈什0.txt
    /// Key：Drops/纳哈什0
    /// </summary>
    public sealed class Drops_纳哈什0_2cc0bd8d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/纳哈什0");


            registry.Drops.Register(table);
        }
    }
}
