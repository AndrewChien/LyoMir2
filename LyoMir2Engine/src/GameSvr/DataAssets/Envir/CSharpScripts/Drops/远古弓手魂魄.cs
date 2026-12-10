using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/远古弓手魂魄.txt
    /// Key：Drops/远古弓手魂魄
    /// </summary>
    public sealed class Drops_远古弓手魂魄_31885f0e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/远古弓手魂魄");


            registry.Drops.Register(table);
        }
    }
}
