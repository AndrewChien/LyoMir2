using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/螳螂.txt
    /// Key：Drops/螳螂
    /// </summary>
    public sealed class Drops_螳螂_41637a2f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/螳螂");


            registry.Drops.Register(table);
        }
    }
}
