using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/足球.txt
    /// Key：Drops/足球
    /// </summary>
    public sealed class Drops_足球_2a64fa81 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/足球");


            registry.Drops.Register(table);
        }
    }
}
