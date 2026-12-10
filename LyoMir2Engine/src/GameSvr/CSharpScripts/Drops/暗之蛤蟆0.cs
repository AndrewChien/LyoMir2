using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/暗之蛤蟆0.txt
    /// Key：Drops/暗之蛤蟆0
    /// </summary>
    public sealed class Drops_暗之蛤蟆0_e9e2efce : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/暗之蛤蟆0");


            registry.Drops.Register(table);
        }
    }
}
