using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/远古武士魂魄0.txt
    /// Key：Drops/远古武士魂魄0
    /// </summary>
    public sealed class Drops_远古武士魂魄0_8e10179f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/远古武士魂魄0");


            registry.Drops.Register(table);
        }
    }
}
