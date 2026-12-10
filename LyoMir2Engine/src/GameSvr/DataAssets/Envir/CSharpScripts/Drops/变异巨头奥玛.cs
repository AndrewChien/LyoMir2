using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/变异巨头奥玛.txt
    /// Key：Drops/变异巨头奥玛
    /// </summary>
    public sealed class Drops_变异巨头奥玛_d0d7e095 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/变异巨头奥玛");


            registry.Drops.Register(table);
        }
    }
}
