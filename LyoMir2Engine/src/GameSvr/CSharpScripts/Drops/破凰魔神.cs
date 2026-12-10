using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/破凰魔神.txt
    /// Key：Drops/破凰魔神
    /// </summary>
    public sealed class Drops_破凰魔神_6d913db4 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/破凰魔神");


            registry.Drops.Register(table);
        }
    }
}
