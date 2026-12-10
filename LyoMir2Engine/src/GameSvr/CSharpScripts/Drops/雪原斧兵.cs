using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/雪原斧兵.txt
    /// Key：Drops/雪原斧兵
    /// </summary>
    public sealed class Drops_雪原斧兵_9fac4746 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/雪原斧兵");


            registry.Drops.Register(table);
        }
    }
}
