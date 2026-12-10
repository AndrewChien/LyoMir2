using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/恶魔之狼0.txt
    /// Key：Drops/恶魔之狼0
    /// </summary>
    public sealed class Drops_恶魔之狼0_b0ae6e8a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/恶魔之狼0");


            registry.Drops.Register(table);
        }
    }
}
