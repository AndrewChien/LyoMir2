using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代蝙蝠.txt
    /// Key：Drops/古代蝙蝠
    /// </summary>
    public sealed class Drops_古代蝙蝠_744bd211 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代蝙蝠");


            registry.Drops.Register(table);
        }
    }
}
