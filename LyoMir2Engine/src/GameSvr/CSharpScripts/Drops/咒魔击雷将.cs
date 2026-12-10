using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/咒魔击雷将.txt
    /// Key：Drops/咒魔击雷将
    /// </summary>
    public sealed class Drops_咒魔击雷将_a8b21a70 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/咒魔击雷将");


            registry.Drops.Register(table);
        }
    }
}
