using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/岩弹0.txt
    /// Key：Drops/岩弹0
    /// </summary>
    public sealed class Drops_岩弹0_38b0b8a7 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/岩弹0");


            registry.Drops.Register(table);
        }
    }
}
