using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/NewbieGuild.txt
    /// Key：Drops/NewbieGuild
    /// </summary>
    public sealed class Drops_NewbieGuild_aca0100d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/NewbieGuild");


            registry.Drops.Register(table);
        }
    }
}
