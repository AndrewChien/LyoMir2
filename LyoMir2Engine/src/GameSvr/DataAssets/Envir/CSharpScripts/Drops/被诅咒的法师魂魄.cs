using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/被诅咒的法师魂魄.txt
    /// Key：Drops/被诅咒的法师魂魄
    /// </summary>
    public sealed class Drops_被诅咒的法师魂魄_5b345b1a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/被诅咒的法师魂魄");


            registry.Drops.Register(table);
        }
    }
}
