using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/卫士.txt
    /// Key：Drops/卫士
    /// </summary>
    public sealed class Drops_卫士_1b573542 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/卫士");


            registry.Drops.Register(table);
        }
    }
}
