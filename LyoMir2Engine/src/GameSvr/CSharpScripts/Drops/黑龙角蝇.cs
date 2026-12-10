using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑龙角蝇.txt
    /// Key：Drops/黑龙角蝇
    /// </summary>
    public sealed class Drops_黑龙角蝇_fdc79edd : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑龙角蝇");


            registry.Drops.Register(table);
        }
    }
}
