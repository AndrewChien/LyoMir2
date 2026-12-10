using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/远古术士魂魄.txt
    /// Key：Drops/远古术士魂魄
    /// </summary>
    public sealed class Drops_远古术士魂魄_0c895573 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/远古术士魂魄");


            registry.Drops.Register(table);
        }
    }
}
