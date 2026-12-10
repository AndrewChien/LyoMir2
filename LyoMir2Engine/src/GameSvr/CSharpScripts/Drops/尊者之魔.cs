using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/尊者之魔.txt
    /// Key：Drops/尊者之魔
    /// </summary>
    public sealed class Drops_尊者之魔_2694876c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/尊者之魔");


            registry.Drops.Register(table);
        }
    }
}
