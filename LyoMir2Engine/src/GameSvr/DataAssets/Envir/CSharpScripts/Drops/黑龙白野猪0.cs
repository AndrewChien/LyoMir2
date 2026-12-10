using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑龙白野猪0.txt
    /// Key：Drops/黑龙白野猪0
    /// </summary>
    public sealed class Drops_黑龙白野猪0_5472d6f8 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑龙白野猪0");


            registry.Drops.Register(table);
        }
    }
}
