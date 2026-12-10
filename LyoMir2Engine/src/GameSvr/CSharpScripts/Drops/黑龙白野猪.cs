using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑龙白野猪.txt
    /// Key：Drops/黑龙白野猪
    /// </summary>
    public sealed class Drops_黑龙白野猪_532dcde4 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑龙白野猪");


            registry.Drops.Register(table);
        }
    }
}
