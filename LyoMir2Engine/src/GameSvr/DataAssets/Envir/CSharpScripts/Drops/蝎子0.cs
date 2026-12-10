using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/蝎子0.txt
    /// Key：Drops/蝎子0
    /// </summary>
    public sealed class Drops_蝎子0_f39bbf6e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/蝎子0");


            registry.Drops.Register(table);
        }
    }
}
