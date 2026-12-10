using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代月之红将0.txt
    /// Key：Drops/古代月之红将0
    /// </summary>
    public sealed class Drops_古代月之红将0_52377356 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代月之红将0");


            registry.Drops.Register(table);
        }
    }
}
