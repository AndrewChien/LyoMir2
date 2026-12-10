using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/尊者之魂0.txt
    /// Key：Drops/尊者之魂0
    /// </summary>
    public sealed class Drops_尊者之魂0_88e8cb7f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/尊者之魂0");


            registry.Drops.Register(table);
        }
    }
}
