using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/多头毒妖鬼.txt
    /// Key：Drops/多头毒妖鬼
    /// </summary>
    public sealed class Drops_多头毒妖鬼_28590322 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/多头毒妖鬼");


            registry.Drops.Register(table);
        }
    }
}
