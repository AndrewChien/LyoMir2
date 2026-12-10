using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/满月之丹墨.txt
    /// Key：Drops/满月之丹墨
    /// </summary>
    public sealed class Drops_满月之丹墨_1efb5e8d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/满月之丹墨");


            registry.Drops.Register(table);
        }
    }
}
