using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/卡瓦尔.txt
    /// Key：Drops/卡瓦尔
    /// </summary>
    public sealed class Drops_卡瓦尔_0cd1bfd4 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/卡瓦尔");


            registry.Drops.Register(table);
        }
    }
}
