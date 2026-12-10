using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/被诅咒的术士魂魄.txt
    /// Key：Drops/被诅咒的术士魂魄
    /// </summary>
    public sealed class Drops_被诅咒的术士魂魄_9ece8d9e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/被诅咒的术士魂魄");


            registry.Drops.Register(table);
        }
    }
}
