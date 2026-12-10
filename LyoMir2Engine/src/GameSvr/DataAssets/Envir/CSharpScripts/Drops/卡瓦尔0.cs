using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/卡瓦尔0.txt
    /// Key：Drops/卡瓦尔0
    /// </summary>
    public sealed class Drops_卡瓦尔0_e88faf0e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/卡瓦尔0");


            registry.Drops.Register(table);
        }
    }
}
