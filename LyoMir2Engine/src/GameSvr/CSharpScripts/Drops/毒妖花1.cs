using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/毒妖花1.txt
    /// Key：Drops/毒妖花1
    /// </summary>
    public sealed class Drops_毒妖花1_a17a04cc : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/毒妖花1");


            registry.Drops.Register(table);
        }
    }
}
