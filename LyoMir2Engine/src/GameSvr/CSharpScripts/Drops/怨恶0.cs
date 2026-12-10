using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/怨恶0.txt
    /// Key：Drops/怨恶0
    /// </summary>
    public sealed class Drops_怨恶0_3e1d4345 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/怨恶0");


            registry.Drops.Register(table);
        }
    }
}
