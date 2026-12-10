using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/重耳壶2.txt
    /// Key：Drops/重耳壶2
    /// </summary>
    public sealed class Drops_重耳壶2_27483ad6 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/重耳壶2");


            registry.Drops.Register(table);
        }
    }
}
