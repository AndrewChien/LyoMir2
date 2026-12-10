using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/重耳壶10.txt
    /// Key：Drops/重耳壶10
    /// </summary>
    public sealed class Drops_重耳壶10_25157ded : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/重耳壶10");


            registry.Drops.Register(table);
        }
    }
}
