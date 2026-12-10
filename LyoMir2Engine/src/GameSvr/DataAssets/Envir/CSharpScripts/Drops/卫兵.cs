using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/卫兵.txt
    /// Key：Drops/卫兵
    /// </summary>
    public sealed class Drops_卫兵_667e0431 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/卫兵");


            registry.Drops.Register(table);
        }
    }
}
