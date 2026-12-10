using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/双头黑虎.txt
    /// Key：Drops/双头黑虎
    /// </summary>
    public sealed class Drops_双头黑虎_b4da17a5 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/双头黑虎");


            registry.Drops.Register(table);
        }
    }
}
