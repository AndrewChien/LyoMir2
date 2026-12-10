using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/腐蚀鬼0.txt
    /// Key：Drops/腐蚀鬼0
    /// </summary>
    public sealed class Drops_腐蚀鬼0_9ac19601 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/腐蚀鬼0");


            registry.Drops.Register(table);
        }
    }
}
