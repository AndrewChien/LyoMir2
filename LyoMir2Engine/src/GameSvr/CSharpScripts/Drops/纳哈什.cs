using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/纳哈什.txt
    /// Key：Drops/纳哈什
    /// </summary>
    public sealed class Drops_纳哈什_0aeceff7 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/纳哈什");


            registry.Drops.Register(table);
        }
    }
}
