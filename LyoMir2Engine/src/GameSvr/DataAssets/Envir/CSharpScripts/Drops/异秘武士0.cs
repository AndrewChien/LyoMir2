using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/异秘武士0.txt
    /// Key：Drops/异秘武士0
    /// </summary>
    public sealed class Drops_异秘武士0_4c62518f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/异秘武士0");


            registry.Drops.Register(table);
        }
    }
}
