using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/冰墙5.txt
    /// Key：Drops/冰墙5
    /// </summary>
    public sealed class Drops_冰墙5_728ff7b4 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/冰墙5");


            registry.Drops.Register(table);
        }
    }
}
