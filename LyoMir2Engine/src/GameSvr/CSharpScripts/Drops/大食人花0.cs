using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/大食人花0.txt
    /// Key：Drops/大食人花0
    /// </summary>
    public sealed class Drops_大食人花0_e4405951 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/大食人花0");


            registry.Drops.Register(table);
        }
    }
}
