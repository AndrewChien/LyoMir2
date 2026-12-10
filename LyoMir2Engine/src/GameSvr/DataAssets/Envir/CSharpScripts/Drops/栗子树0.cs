using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/栗子树0.txt
    /// Key：Drops/栗子树0
    /// </summary>
    public sealed class Drops_栗子树0_bb59b02f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/栗子树0");


            registry.Drops.Register(table);
        }
    }
}
