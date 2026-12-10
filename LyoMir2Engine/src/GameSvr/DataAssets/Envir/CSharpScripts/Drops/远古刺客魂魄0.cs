using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/远古刺客魂魄0.txt
    /// Key：Drops/远古刺客魂魄0
    /// </summary>
    public sealed class Drops_远古刺客魂魄0_ac15a5c6 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/远古刺客魂魄0");


            registry.Drops.Register(table);
        }
    }
}
