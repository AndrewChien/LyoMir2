using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/魔石巨人0.txt
    /// Key：Drops/魔石巨人0
    /// </summary>
    public sealed class Drops_魔石巨人0_3c552cc5 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/魔石巨人0");


            registry.Drops.Register(table);
        }
    }
}
