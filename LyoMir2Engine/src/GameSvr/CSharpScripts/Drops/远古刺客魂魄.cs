using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/远古刺客魂魄.txt
    /// Key：Drops/远古刺客魂魄
    /// </summary>
    public sealed class Drops_远古刺客魂魄_2f50bd0a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/远古刺客魂魄");


            registry.Drops.Register(table);
        }
    }
}
