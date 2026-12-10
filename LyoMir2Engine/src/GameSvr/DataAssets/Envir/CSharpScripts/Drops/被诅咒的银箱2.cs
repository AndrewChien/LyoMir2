using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/被诅咒的银箱2.txt
    /// Key：Drops/被诅咒的银箱2
    /// </summary>
    public sealed class Drops_被诅咒的银箱2_8f65bb52 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/被诅咒的银箱2");


            registry.Drops.Register(table);
        }
    }
}
