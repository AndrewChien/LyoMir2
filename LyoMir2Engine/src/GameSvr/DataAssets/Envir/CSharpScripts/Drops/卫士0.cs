using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/卫士0.txt
    /// Key：Drops/卫士0
    /// </summary>
    public sealed class Drops_卫士0_0c54f7ca : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/卫士0");


            registry.Drops.Register(table);
        }
    }
}
