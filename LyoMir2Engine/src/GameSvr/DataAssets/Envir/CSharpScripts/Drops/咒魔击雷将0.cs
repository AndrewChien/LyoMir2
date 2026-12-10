using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/咒魔击雷将0.txt
    /// Key：Drops/咒魔击雷将0
    /// </summary>
    public sealed class Drops_咒魔击雷将0_5ff8d340 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/咒魔击雷将0");


            registry.Drops.Register(table);
        }
    }
}
