using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/阿卡沙0.txt
    /// Key：Drops/阿卡沙0
    /// </summary>
    public sealed class Drops_阿卡沙0_5e5a85aa : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/阿卡沙0");


            registry.Drops.Register(table);
        }
    }
}
