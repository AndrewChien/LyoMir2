using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/满月之魔神.txt
    /// Key：Drops/满月之魔神
    /// </summary>
    public sealed class Drops_满月之魔神_2de09fab : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/满月之魔神");


            registry.Drops.Register(table);
        }
    }
}
