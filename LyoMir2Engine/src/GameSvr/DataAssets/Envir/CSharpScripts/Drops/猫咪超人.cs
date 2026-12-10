using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/猫咪超人.txt
    /// Key：Drops/猫咪超人
    /// </summary>
    public sealed class Drops_猫咪超人_79850d4e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/猫咪超人");


            registry.Drops.Register(table);
        }
    }
}
