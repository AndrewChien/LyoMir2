using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑龙蝙蝠.txt
    /// Key：Drops/黑龙蝙蝠
    /// </summary>
    public sealed class Drops_黑龙蝙蝠_12ec60f1 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑龙蝙蝠");


            registry.Drops.Register(table);
        }
    }
}
