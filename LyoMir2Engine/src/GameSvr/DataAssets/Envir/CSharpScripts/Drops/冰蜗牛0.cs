using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/冰蜗牛0.txt
    /// Key：Drops/冰蜗牛0
    /// </summary>
    public sealed class Drops_冰蜗牛0_b106fd0f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/冰蜗牛0");


            registry.Drops.Register(table);
        }
    }
}
