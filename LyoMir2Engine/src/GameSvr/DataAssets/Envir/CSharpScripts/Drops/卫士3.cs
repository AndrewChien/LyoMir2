using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/卫士3.txt
    /// Key：Drops/卫士3
    /// </summary>
    public sealed class Drops_卫士3_69e5f5c0 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/卫士3");


            registry.Drops.Register(table);
        }
    }
}
