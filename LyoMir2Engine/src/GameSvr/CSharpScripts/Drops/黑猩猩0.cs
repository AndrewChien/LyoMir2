using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑猩猩0.txt
    /// Key：Drops/黑猩猩0
    /// </summary>
    public sealed class Drops_黑猩猩0_50be4be2 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑猩猩0");


            registry.Drops.Register(table);
        }
    }
}
