using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/瘟疫统领.txt
    /// Key：Drops/瘟疫统领
    /// </summary>
    public sealed class Drops_瘟疫统领_8b3ed683 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/瘟疫统领");


            registry.Drops.Register(table);
        }
    }
}
