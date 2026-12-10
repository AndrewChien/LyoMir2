using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/暗黑守护将.txt
    /// Key：Drops/暗黑守护将
    /// </summary>
    public sealed class Drops_暗黑守护将_903ffcab : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/暗黑守护将");


            registry.Drops.Register(table);
        }
    }
}
