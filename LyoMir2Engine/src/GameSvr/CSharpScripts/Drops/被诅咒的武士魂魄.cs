using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/被诅咒的武士魂魄.txt
    /// Key：Drops/被诅咒的武士魂魄
    /// </summary>
    public sealed class Drops_被诅咒的武士魂魄_fc888d3a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/被诅咒的武士魂魄");


            registry.Drops.Register(table);
        }
    }
}
