using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/火龙神像.txt
    /// Key：Drops/火龙神像
    /// </summary>
    public sealed class Drops_火龙神像_9113fc72 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/火龙神像");


            registry.Drops.Register(table);
        }
    }
}
