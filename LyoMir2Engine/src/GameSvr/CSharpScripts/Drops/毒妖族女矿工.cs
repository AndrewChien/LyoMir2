using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/毒妖族女矿工.txt
    /// Key：Drops/毒妖族女矿工
    /// </summary>
    public sealed class Drops_毒妖族女矿工_a50b338f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/毒妖族女矿工");


            registry.Drops.Register(table);
        }
    }
}
