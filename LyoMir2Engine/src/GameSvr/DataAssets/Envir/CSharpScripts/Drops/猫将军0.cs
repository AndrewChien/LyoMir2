using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/猫将军0.txt
    /// Key：Drops/猫将军0
    /// </summary>
    public sealed class Drops_猫将军0_4ff04f3a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/猫将军0");


            registry.Drops.Register(table);
        }
    }
}
