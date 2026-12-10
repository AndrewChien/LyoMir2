using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/月之祖玛卫士0.txt
    /// Key：Drops/月之祖玛卫士0
    /// </summary>
    public sealed class Drops_月之祖玛卫士0_be6dd0db : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/月之祖玛卫士0");


            registry.Drops.Register(table);
        }
    }
}
