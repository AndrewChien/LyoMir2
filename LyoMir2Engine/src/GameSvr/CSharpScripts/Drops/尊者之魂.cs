using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/尊者之魂.txt
    /// Key：Drops/尊者之魂
    /// </summary>
    public sealed class Drops_尊者之魂_bf80d1d1 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/尊者之魂");


            registry.Drops.Register(table);
        }
    }
}
