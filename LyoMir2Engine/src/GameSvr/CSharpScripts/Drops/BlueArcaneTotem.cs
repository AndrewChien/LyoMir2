using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/BlueArcaneTotem.txt
    /// Key：Drops/BlueArcaneTotem
    /// </summary>
    public sealed class Drops_BlueArcaneTotem_52e7885f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/BlueArcaneTotem");


            registry.Drops.Register(table);
        }
    }
}
