using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/怨恶.txt
    /// Key：Drops/怨恶
    /// </summary>
    public sealed class Drops_怨恶_ff1f2dbc : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/怨恶");


            registry.Drops.Register(table);
        }
    }
}
