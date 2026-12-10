using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/冰蜗牛.txt
    /// Key：Drops/冰蜗牛
    /// </summary>
    public sealed class Drops_冰蜗牛_b219264e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/冰蜗牛");


            registry.Drops.Register(table);
        }
    }
}
