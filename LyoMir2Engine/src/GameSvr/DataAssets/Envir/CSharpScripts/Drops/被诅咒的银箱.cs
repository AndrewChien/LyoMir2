using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/被诅咒的银箱.txt
    /// Key：Drops/被诅咒的银箱
    /// </summary>
    public sealed class Drops_被诅咒的银箱_090fcde3 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/被诅咒的银箱");


            registry.Drops.Register(table);
        }
    }
}
