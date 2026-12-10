using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/雷帝.txt
    /// Key：Drops/雷帝
    /// </summary>
    public sealed class Drops_雷帝_accfc022 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/雷帝");


            registry.Drops.Register(table);
        }
    }
}
