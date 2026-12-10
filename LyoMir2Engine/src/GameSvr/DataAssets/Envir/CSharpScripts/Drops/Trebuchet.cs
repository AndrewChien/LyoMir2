using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/Trebuchet.txt
    /// Key：Drops/Trebuchet
    /// </summary>
    public sealed class Drops_Trebuchet_31728130 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/Trebuchet");


            registry.Drops.Register(table);
        }
    }
}
