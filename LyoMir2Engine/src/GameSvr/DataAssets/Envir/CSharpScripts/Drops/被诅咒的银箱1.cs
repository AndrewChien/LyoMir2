using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/被诅咒的银箱1.txt
    /// Key：Drops/被诅咒的银箱1
    /// </summary>
    public sealed class Drops_被诅咒的银箱1_b77b5309 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/被诅咒的银箱1");


            registry.Drops.Register(table);
        }
    }
}
