using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/度量宫术士.txt
    /// Key：Drops/度量宫术士
    /// </summary>
    public sealed class Drops_度量宫术士_1b73c93b : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/度量宫术士");


            registry.Drops.Register(table);
        }
    }
}
