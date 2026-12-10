using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/GiGateSouth.txt
    /// Key：Drops/GiGateSouth
    /// </summary>
    public sealed class Drops_GiGateSouth_ad61b9e7 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/GiGateSouth");


            registry.Drops.Register(table);
        }
    }
}
