using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/小蝙蝠.txt
    /// Key：Drops/小蝙蝠
    /// </summary>
    public sealed class Drops_小蝙蝠_ceafa217 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/小蝙蝠");


            registry.Drops.Register(table);
        }
    }
}
