using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/RedArcaneTotem.txt
    /// Key：Drops/RedArcaneTotem
    /// </summary>
    public sealed class Drops_RedArcaneTotem_8551b7d2 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/RedArcaneTotem");


            registry.Drops.Register(table);
        }
    }
}
