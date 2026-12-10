using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/兔子0.txt
    /// Key：Drops/兔子0
    /// </summary>
    public sealed class Drops_兔子0_a2e8422c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/兔子0");


            registry.Drops.Register(table);
        }
    }
}
