using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/瘟疫蟾蜍.txt
    /// Key：Drops/瘟疫蟾蜍
    /// </summary>
    public sealed class Drops_瘟疫蟾蜍_584407b7 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/瘟疫蟾蜍");


            registry.Drops.Register(table);
        }
    }
}
