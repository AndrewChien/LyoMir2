using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/异秘武士.txt
    /// Key：Drops/异秘武士
    /// </summary>
    public sealed class Drops_异秘武士_66a5caf9 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/异秘武士");


            registry.Drops.Register(table);
        }
    }
}
