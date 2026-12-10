using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/YellowArcaneTotem.txt
    /// Key：Drops/YellowArcaneTotem
    /// </summary>
    public sealed class Drops_YellowArcaneTotem_02d20700 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/YellowArcaneTotem");


            registry.Drops.Register(table);
        }
    }
}
