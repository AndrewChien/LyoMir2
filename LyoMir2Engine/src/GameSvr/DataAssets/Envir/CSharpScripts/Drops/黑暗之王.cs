using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑暗之王.txt
    /// Key：Drops/黑暗之王
    /// </summary>
    public sealed class Drops_黑暗之王_e4768e03 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑暗之王");


            registry.Drops.Register(table);
        }
    }
}
