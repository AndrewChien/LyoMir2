using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/OlympicFlame.txt
    /// Key：Drops/OlympicFlame
    /// </summary>
    public sealed class Drops_OlympicFlame_57759f7e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/OlympicFlame");


            registry.Drops.Register(table);
        }
    }
}
