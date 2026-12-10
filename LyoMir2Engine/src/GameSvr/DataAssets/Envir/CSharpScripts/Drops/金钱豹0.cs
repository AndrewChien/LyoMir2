using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/金钱豹0.txt
    /// Key：Drops/金钱豹0
    /// </summary>
    public sealed class Drops_金钱豹0_4bd1f43e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/金钱豹0");


            registry.Drops.Register(table);
        }
    }
}
