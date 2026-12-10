using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/毒妖族矿工.txt
    /// Key：Drops/毒妖族矿工
    /// </summary>
    public sealed class Drops_毒妖族矿工_086c21b3 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/毒妖族矿工");


            registry.Drops.Register(table);
        }
    }
}
