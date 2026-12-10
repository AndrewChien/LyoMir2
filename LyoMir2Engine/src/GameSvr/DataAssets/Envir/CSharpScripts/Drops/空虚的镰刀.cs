using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/空虚的镰刀.txt
    /// Key：Drops/空虚的镰刀
    /// </summary>
    public sealed class Drops_空虚的镰刀_e1cb2542 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/空虚的镰刀");


            registry.Drops.Register(table);
        }
    }
}
