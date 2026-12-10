using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/满月之白野猪.txt
    /// Key：Drops/满月之白野猪
    /// </summary>
    public sealed class Drops_满月之白野猪_2e1e0a4c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/满月之白野猪");


            registry.Drops.Register(table);
        }
    }
}
