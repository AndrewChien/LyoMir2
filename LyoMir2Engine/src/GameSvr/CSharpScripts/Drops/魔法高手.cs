using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/魔法高手.txt
    /// Key：Drops/魔法高手
    /// </summary>
    public sealed class Drops_魔法高手_3bb318f6 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/魔法高手");


            registry.Drops.Register(table);
        }
    }
}
