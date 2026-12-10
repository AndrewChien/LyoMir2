using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/雷帝3.txt
    /// Key：Drops/雷帝3
    /// </summary>
    public sealed class Drops_雷帝3_95039bb8 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/雷帝3");


            registry.Drops.Register(table);
        }
    }
}
