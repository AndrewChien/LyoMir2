using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/腐食虫.txt
    /// Key：Drops/腐食虫
    /// </summary>
    public sealed class Drops_腐食虫_0cc25331 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/腐食虫");


            registry.Drops.Register(table);
        }
    }
}
