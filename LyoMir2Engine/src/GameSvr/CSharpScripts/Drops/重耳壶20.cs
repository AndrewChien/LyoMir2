using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/重耳壶20.txt
    /// Key：Drops/重耳壶20
    /// </summary>
    public sealed class Drops_重耳壶20_c5f2c458 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/重耳壶20");


            registry.Drops.Register(table);
        }
    }
}
