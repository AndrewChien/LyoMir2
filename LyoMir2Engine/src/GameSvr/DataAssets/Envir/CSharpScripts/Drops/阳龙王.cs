using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/阳龙王.txt
    /// Key：Drops/阳龙王
    /// </summary>
    public sealed class Drops_阳龙王_07f63602 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/阳龙王");


            registry.Drops.Register(table);
        }
    }
}
