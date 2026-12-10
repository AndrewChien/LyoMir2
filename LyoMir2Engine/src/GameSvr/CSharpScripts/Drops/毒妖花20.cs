using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/毒妖花20.txt
    /// Key：Drops/毒妖花20
    /// </summary>
    public sealed class Drops_毒妖花20_5a65f859 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/毒妖花20");


            registry.Drops.Register(table);
        }
    }
}
