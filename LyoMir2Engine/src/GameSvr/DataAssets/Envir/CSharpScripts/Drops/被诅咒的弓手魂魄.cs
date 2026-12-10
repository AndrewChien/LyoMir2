using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/被诅咒的弓手魂魄.txt
    /// Key：Drops/被诅咒的弓手魂魄
    /// </summary>
    public sealed class Drops_被诅咒的弓手魂魄_64de9ceb : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/被诅咒的弓手魂魄");


            registry.Drops.Register(table);
        }
    }
}
