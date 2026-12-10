using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/恶魔蝙蝠.txt
    /// Key：Drops/恶魔蝙蝠
    /// </summary>
    public sealed class Drops_恶魔蝙蝠_a0e2ea53 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/恶魔蝙蝠");


            registry.Drops.Register(table);
        }
    }
}
