using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代骸骨鬼王.txt
    /// Key：Drops/古代骸骨鬼王
    /// </summary>
    public sealed class Drops_古代骸骨鬼王_b253f955 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代骸骨鬼王");


            registry.Drops.Register(table);
        }
    }
}
