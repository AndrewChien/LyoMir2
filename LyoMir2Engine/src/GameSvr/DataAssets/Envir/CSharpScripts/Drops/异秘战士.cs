using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/异秘战士.txt
    /// Key：Drops/异秘战士
    /// </summary>
    public sealed class Drops_异秘战士_a5475e0b : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/异秘战士");


            registry.Drops.Register(table);
        }
    }
}
