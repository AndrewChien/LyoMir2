using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/尊者之王.txt
    /// Key：Drops/尊者之王
    /// </summary>
    public sealed class Drops_尊者之王_2c77897c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/尊者之王");


            registry.Drops.Register(table);
        }
    }
}
