using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑暗冤魂.txt
    /// Key：Drops/黑暗冤魂
    /// </summary>
    public sealed class Drops_黑暗冤魂_0a19d998 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑暗冤魂");


            registry.Drops.Register(table);
        }
    }
}
