using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代骸骨盘王.txt
    /// Key：Drops/古代骸骨盘王
    /// </summary>
    public sealed class Drops_古代骸骨盘王_bfedb71b : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代骸骨盘王");


            registry.Drops.Register(table);
        }
    }
}
