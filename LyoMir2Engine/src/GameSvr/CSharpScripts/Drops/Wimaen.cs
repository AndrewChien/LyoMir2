using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/Wimaen.txt
    /// Key：Drops/Wimaen
    /// </summary>
    public sealed class Drops_Wimaen_c70bac2f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/Wimaen");


            registry.Drops.Register(table);
        }
    }
}
