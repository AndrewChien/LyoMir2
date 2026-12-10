using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/雷帝1.txt
    /// Key：Drops/雷帝1
    /// </summary>
    public sealed class Drops_雷帝1_0871f125 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/雷帝1");


            registry.Drops.Register(table);
        }
    }
}
