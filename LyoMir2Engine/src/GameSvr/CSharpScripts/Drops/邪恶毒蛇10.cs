using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/邪恶毒蛇10.txt
    /// Key：Drops/邪恶毒蛇10
    /// </summary>
    public sealed class Drops_邪恶毒蛇10_3f121756 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/邪恶毒蛇10");


            registry.Drops.Register(table);
        }
    }
}
