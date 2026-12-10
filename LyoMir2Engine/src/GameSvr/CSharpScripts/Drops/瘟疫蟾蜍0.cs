using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/瘟疫蟾蜍0.txt
    /// Key：Drops/瘟疫蟾蜍0
    /// </summary>
    public sealed class Drops_瘟疫蟾蜍0_7ec10893 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/瘟疫蟾蜍0");


            registry.Drops.Register(table);
        }
    }
}
