using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/铁锤猫卫0.txt
    /// Key：Drops/铁锤猫卫0
    /// </summary>
    public sealed class Drops_铁锤猫卫0_21d0a9fd : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/铁锤猫卫0");


            registry.Drops.Register(table);
        }
    }
}
