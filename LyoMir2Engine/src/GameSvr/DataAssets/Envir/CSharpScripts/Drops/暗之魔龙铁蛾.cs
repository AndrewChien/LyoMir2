using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/暗之魔龙铁蛾.txt
    /// Key：Drops/暗之魔龙铁蛾
    /// </summary>
    public sealed class Drops_暗之魔龙铁蛾_a7cf46fc : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/暗之魔龙铁蛾");


            registry.Drops.Register(table);
        }
    }
}
