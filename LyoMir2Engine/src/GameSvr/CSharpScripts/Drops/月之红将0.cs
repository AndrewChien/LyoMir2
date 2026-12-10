using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/月之红将0.txt
    /// Key：Drops/月之红将0
    /// </summary>
    public sealed class Drops_月之红将0_719df566 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/月之红将0");


            registry.Drops.Register(table);
        }
    }
}
