using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/猫将军.txt
    /// Key：Drops/猫将军
    /// </summary>
    public sealed class Drops_猫将军_5e64ccf5 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/猫将军");


            registry.Drops.Register(table);
        }
    }
}
