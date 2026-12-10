using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/冰霜雪人0.txt
    /// Key：Drops/冰霜雪人0
    /// </summary>
    public sealed class Drops_冰霜雪人0_112e1c1c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/冰霜雪人0");


            registry.Drops.Register(table);
        }
    }
}
