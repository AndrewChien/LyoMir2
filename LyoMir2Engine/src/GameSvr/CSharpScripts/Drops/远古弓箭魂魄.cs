using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/远古弓箭魂魄.txt
    /// Key：Drops/远古弓箭魂魄
    /// </summary>
    public sealed class Drops_远古弓箭魂魄_a1f6d95b : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/远古弓箭魂魄");


            registry.Drops.Register(table);
        }
    }
}
