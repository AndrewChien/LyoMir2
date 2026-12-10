using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/变异空虚的镰刀.txt
    /// Key：Drops/变异空虚的镰刀
    /// </summary>
    public sealed class Drops_变异空虚的镰刀_519ac06d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/变异空虚的镰刀");


            registry.Drops.Register(table);
        }
    }
}
