using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/魔芋精灵0.txt
    /// Key：Drops/魔芋精灵0
    /// </summary>
    public sealed class Drops_魔芋精灵0_d27b857f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/魔芋精灵0");


            registry.Drops.Register(table);
        }
    }
}
