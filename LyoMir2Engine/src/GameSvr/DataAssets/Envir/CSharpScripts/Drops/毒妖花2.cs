using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/毒妖花2.txt
    /// Key：Drops/毒妖花2
    /// </summary>
    public sealed class Drops_毒妖花2_7d182592 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/毒妖花2");


            registry.Drops.Register(table);
        }
    }
}
