using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/被诅咒的秦陵枪兵.txt
    /// Key：Drops/被诅咒的秦陵枪兵
    /// </summary>
    public sealed class Drops_被诅咒的秦陵枪兵_d62cf798 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/被诅咒的秦陵枪兵");


            registry.Drops.Register(table);
        }
    }
}
