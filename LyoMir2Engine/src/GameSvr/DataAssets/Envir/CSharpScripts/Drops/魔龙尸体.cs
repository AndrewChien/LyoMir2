using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/魔龙尸体.txt
    /// Key：Drops/魔龙尸体
    /// </summary>
    public sealed class Drops_魔龙尸体_10fd5ff6 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/魔龙尸体");


            registry.Drops.Register(table);
        }
    }
}
