using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/尊者之魔0.txt
    /// Key：Drops/尊者之魔0
    /// </summary>
    public sealed class Drops_尊者之魔0_937d954e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/尊者之魔0");


            registry.Drops.Register(table);
        }
    }
}
