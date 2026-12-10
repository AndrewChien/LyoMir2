using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/GreenArcaneTotem.txt
    /// Key：Drops/GreenArcaneTotem
    /// </summary>
    public sealed class Drops_GreenArcaneTotem_10be5895 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/GreenArcaneTotem");


            registry.Drops.Register(table);
        }
    }
}
