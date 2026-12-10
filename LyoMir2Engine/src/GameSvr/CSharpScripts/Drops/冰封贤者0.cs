using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/冰封贤者0.txt
    /// Key：Drops/冰封贤者0
    /// </summary>
    public sealed class Drops_冰封贤者0_3f464aec : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/冰封贤者0");


            registry.Drops.Register(table);
        }
    }
}
