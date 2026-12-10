using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/毒妖族矿工0.txt
    /// Key：Drops/毒妖族矿工0
    /// </summary>
    public sealed class Drops_毒妖族矿工0_75ebb519 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/毒妖族矿工0");


            registry.Drops.Register(table);
        }
    }
}
