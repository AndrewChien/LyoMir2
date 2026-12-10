using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代腐蚀鬼0.txt
    /// Key：Drops/古代腐蚀鬼0
    /// </summary>
    public sealed class Drops_古代腐蚀鬼0_39ccda18 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代腐蚀鬼0");


            registry.Drops.Register(table);
        }
    }
}
