using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/南蛮黑虎.txt
    /// Key：Drops/南蛮黑虎
    /// </summary>
    public sealed class Drops_南蛮黑虎_627fc67e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/南蛮黑虎");


            registry.Drops.Register(table);
        }
    }
}
