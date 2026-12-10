using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/毒妖花10.txt
    /// Key：Drops/毒妖花10
    /// </summary>
    public sealed class Drops_毒妖花10_ab097424 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/毒妖花10");


            registry.Drops.Register(table);
        }
    }
}
