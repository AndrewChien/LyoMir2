using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/被诅咒的秦陵弓兵.txt
    /// Key：Drops/被诅咒的秦陵弓兵
    /// </summary>
    public sealed class Drops_被诅咒的秦陵弓兵_58b1b607 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/被诅咒的秦陵弓兵");


            registry.Drops.Register(table);
        }
    }
}
