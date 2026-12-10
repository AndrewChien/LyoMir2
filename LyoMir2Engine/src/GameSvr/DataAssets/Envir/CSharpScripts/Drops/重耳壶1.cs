using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/重耳壶1.txt
    /// Key：Drops/重耳壶1
    /// </summary>
    public sealed class Drops_重耳壶1_510f9b92 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/重耳壶1");


            registry.Drops.Register(table);
        }
    }
}
